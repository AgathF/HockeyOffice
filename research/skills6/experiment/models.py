"""Small weighted estimators. Caller fits input transforms on training rows only.

The interface takes no test labels. Fractional binary responses are success
rates with weights proportional to attempts. Both data losses are means.
For a trainable layer, add lambda * ||W||^2 / 2, never penalize biases.
Validation uses weighted MSE or weighted binary cross-entropy, without L2.
"""
import numpy as np

try:
    from catboost import CatBoostClassifier, CatBoostRegressor, Pool
except (ImportError, OSError, ValueError) as error:
    HAS_CAT = False
    CAT_ERROR = f"{type(error).__name__}: {error}"
else:
    HAS_CAT = True
    CAT_ERROR = ""

# Descending order is intentional: choose the stronger penalty on ties.
PENALTIES = (1.0, 0.1, 0.01, 0.001, 0.0001)
L2 = 0.001
LR = 0.01
EPOCHS = 180
PATIENCE = 18


def _validate(x, y, w, binary):
    x, y, w = (np.asarray(z, dtype=np.float64) for z in (x, y, w))
    if x.ndim != 2 or y.shape != (len(x),) or w.shape != y.shape or not len(x):
        raise ValueError("Expected a non-empty matrix and matching 1D outcomes and weights")
    if not all(np.isfinite(z).all() for z in (x, y, w)):
        raise ValueError("Data must be finite")
    if np.any(w < 0) or not np.isfinite(w.sum()) or w.sum() <= 0:
        raise ValueError("Invalid exposure weights")
    if binary and (np.any(y < 0) or np.any(y > 1)):
        raise ValueError("Binary response must be a fraction in [0, 1]")
    positive = w > 0
    return x[positive], y[positive], w[positive]


def _predictor(fn, features, steps, setting, trained):
    def predict(A):
        A = np.asarray(A, dtype=np.float64)
        if A.ndim != 2 or A.shape[1] != features or not np.isfinite(A).all():
            raise ValueError("Invalid prediction matrix")
        if not len(A):
            return np.empty(0)
        p = np.asarray(fn(A), dtype=np.float64)
        if p.shape != (len(A),) or not np.isfinite(p).all():
            raise ArithmeticError("Invalid predictions")
        return p
    predict.steps = int(steps)      # retained epoch / tree count / Newton iterations
    predict.trained = int(trained)  # includes iterations after the best validation score
    predict.setting = setting
    return predict


def _sigmoid(z):
    return 1.0 / (1.0 + np.exp(-np.clip(z, -60.0, 60.0)))


def _logit(rate):
    p = np.clip(rate, 1e-10, 1.0 - 1e-10)
    return float(np.log(p) - np.log1p(-p))


def _val(logits, y, w, binary):
    # logaddexp avoids taking logarithms of rounded probabilities.
    loss = np.logaddexp(0.0, logits) - y*logits if binary else (logits-y)**2
    return float(w @ loss)


def _logistic(X, y, w, lam):
    """Damped Newton on average Bernoulli loss + L2, using aggregated counts."""
    z = np.column_stack((np.ones(len(X)), X))
    reg = np.full(z.shape[1], lam)
    reg[0] = 0.0
    b = np.zeros(len(reg))
    b[0] = _logit(w @ y)

    def loss(beta):
        return _val(z @ beta, y, w, True) + 0.5 * ((reg*beta) @ beta)

    for step in range(1, 41):
        p = _sigmoid(z @ b)
        grad = z.T @ (w * (p-y)) + reg*b
        if np.max(np.abs(grad)) < 1e-10:
            break
        hessian = z.T @ ((w*p*(1-p))[:, None]*z) + np.diag(reg)
        direction = np.linalg.solve(hessian, grad)
        old = loss(b)
        projected = float(grad @ direction)
        size = 1.0
        while size > 1e-9 and loss(b - size*direction) > old - 1e-4*size*projected:
            size *= 0.5
        if size <= 1e-9:
            break
        b -= size*direction
    return b, step


def _linear(X, y, w, V, v, vw, binary):
    if not binary:
        # Weighted centering gives the exact unpenalized intercept.
        mx, my = w @ X, float(w @ y)
        Z = X - mx
        gram = Z.T @ (w[:, None]*Z)
        target = Z.T @ (w*(y-my))
    best = np.inf
    for penalty in PENALTIES:
        if binary:
            b, steps = _logistic(X, y, w, penalty)
        else:
            coef = np.linalg.solve(gram + penalty*np.eye(X.shape[1]), target)
            b = np.r_[my - mx @ coef, coef]
            steps = 1
        score = _val(V @ b[1:] + b[0], v, vw, binary)
        if score < best:
            best, chosen, n, lam = score, b, steps, penalty

    def predict(A):
        raw = A @ chosen[1:] + chosen[0]
        return _sigmoid(raw) if binary else raw
    name = "Logistic" if binary else "Ridge"
    return _predictor(predict, X.shape[1], n, f"{name} L2={lam:g}", n)


def _initialize(width, seed, bias):
    rng = np.random.default_rng(seed)
    def layer(a, b):
        bound = np.sqrt(6.0/(a+b))
        return rng.uniform(-bound, bound, (a, b))
    return [layer(width, 32), np.zeros(32), layer(32, 16), np.zeros(16),
            layer(16, 1)*0.1, np.array([bias])]


def _forward(params, x):
    a, b, c, d, e, f = params
    h1 = np.tanh(x @ a + b)
    h2 = np.tanh(h1 @ c + d)
    return h1, h2, (h2 @ e + f).ravel()


def _gradient(params, x, y, w, binary):
    """Derivative of mean cross-entropy or half MSE plus the layer penalty."""
    h1, h2, z = _forward(params, x)
    a, _, c, _, e, _ = params
    g3 = (w*((_sigmoid(z) if binary else z)-y))[:, None]
    g2 = (g3 @ e.T)*(1.0-h2*h2)
    g1 = (g2 @ c.T)*(1.0-h1*h1)
    return [x.T @ g1 + L2*a, g1.sum(axis=0),
            h1.T @ g2 + L2*c, g2.sum(axis=0),
            h2.T @ g3 + L2*e, g3.sum(axis=0)]


def _mlp(X, y, w, V, v, vw, binary, seed):
    if binary:
        bias = _logit(w @ y)
    else:
        bias = 0.0
        center = float(w @ y)
        scale = max(float(np.sqrt(w @ ((y-center)**2))), 1e-10)
        y = (y-center)/scale
    params = _initialize(X.shape[1], seed, bias)
    first = [np.zeros_like(p) for p in params]
    second = [np.zeros_like(p) for p in params]
    best, retained = np.inf, 0
    # One deterministic full batch per epoch. Validation affects stopping only.
    for epoch in range(1, EPOCHS+1):
        gradients = _gradient(params, X, y, w, binary)
        for p, m, s, g in zip(params, first, second, gradients):
            m *= 0.9
            m += 0.1*g
            s *= 0.999
            s += 0.001*g*g
            p -= LR*(m/(1-0.9**epoch))/(np.sqrt(s/(1-0.999**epoch)) + 1e-8)
        logits = _forward(params,V)[2]
        score = _val(logits if binary else center+scale*logits, v, vw, binary)
        if score < best:
            best, retained = score, epoch
            checkpoint = [p.copy() for p in params]
        elif epoch-retained >= PATIENCE:
            break

    def predict(A):
        out = _forward(checkpoint,A)[2]
        return _sigmoid(out) if binary else center + scale*out
    desc = f"32/16 tanh Adam lr={LR:g} L2={L2:g} seed={seed} stop={epoch}"
    return _predictor(predict, X.shape[1], retained, desc, epoch)


def _cat(X, y, w, V, v, vw, binary, seed):
    # CrossEntropy accepts fractional targets. Logloss would apply a class cutoff.
    # https://catboost.ai/docs/en/concepts/python-reference_catboostclassifier_fit
    model_type = CatBoostClassifier if binary else CatBoostRegressor
    objective = "CrossEntropy" if binary else "RMSE"
    model = model_type(iterations=240, depth=4, learning_rate=0.05, l2_leaf_reg=4,
                       loss_function=objective, eval_metric=objective,
                       random_seed=int(seed), thread_count=1, task_type="CPU",
                       allow_writing_files=False, verbose=False)
    model.fit(Pool(X, label=y, weight=w), eval_set=Pool(V, label=v, weight=vw),
              early_stopping_rounds=24, use_best_model=True)
    trained = len(model.get_evals_result()["validation"][objective])

    def predict(A):
        if binary:
            return model.predict(A, prediction_type="Probability", thread_count=1)[:, 1]
        return model.predict(A, prediction_type="RawFormulaVal", thread_count=1)
    desc = f"CatBoost {objective} depth=4 lr=0.05 l2_leaf_reg=4 seed={seed} stop={trained}"
    return _predictor(predict, X.shape[1], model.tree_count_, desc, trained)


def fit(method, X, y, w, V, v, vw, binary, seed):
    """Return predict(A) with .steps, .trained and .setting. Use train-split scaling upstream."""
    if method not in ("linear", "mlp", "catboost"):
        raise ValueError(f"Unknown method {method!r}")
    if method == "catboost" and not HAS_CAT:
        raise ImportError("CatBoost unavailable. " + CAT_ERROR)
    X, y, w = _validate(X, y, w, binary)
    V, v, vw = _validate(V, v, vw, binary)
    if X.shape[1] != V.shape[1]:
        raise ValueError("Train and validation must have the same columns")
    if method == "catboost":
        return _cat(X, y, w, V, v, vw, binary, seed)
    w, vw = w/w.sum(), vw/vw.sum()
    if method == "linear":
        return _linear(X, y, w, V, v, vw, binary)
    return _mlp(X, y, w, V, v, vw, binary, seed)
