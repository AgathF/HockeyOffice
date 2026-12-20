"""Numerical checks on small invented matrices only. No project data or model files."""
import unittest
import numpy as np
import models as m


class ModelChecks(unittest.TestCase):
    def setUp(self):
        rng = np.random.default_rng(413)
        self.x = rng.normal(size=(90, 4))
        self.v = rng.normal(size=(40, 4))
        self.w = rng.integers(1, 21, size=len(self.x))
        self.vw = rng.integers(1, 21, size=len(self.v))
        self.b = np.array([1.5, 0.0, -0.5, 0.7])

    def model(self, method, binary=False):
        if binary:
            y, v = m._sigmoid(self.x @ self.b-0.8), m._sigmoid(self.v @ self.b-0.8)
        else:
            y, v = self.x @ self.b+31, self.v @ self.b+31
        return m.fit(method, self.x, y, self.w, self.v, v, self.vw, binary, 13), v

    def test_ridge_closed_form(self):
        # A symmetric design with variance 1 has slope a/(1+lambda).
        a = np.array([[-1.], [1.]])
        y = 9+4*a[:, 0]
        fit = m.fit("linear", a, y, [1,1], a, 9+2*a[:, 0], [1,1], False, 4)
        np.testing.assert_allclose(fit(a), [7,11], atol=1e-11)
        self.assertIn("L2=1",fit.setting)

    def test_logistic_fractional_attempts(self):
        # Success proportions with exposure weights must fit the same coefficients
        # as expanded, observed zero/one outcomes.
        x = np.array([[-1.], [0.], [1.]])
        n = np.array([10, 7, 9])
        k = np.array([1, 2, 8])
        y = k/n
        long_y = np.concatenate([np.arange(t)<s for s,t in zip(k,n)]).astype(float)
        f1 = m.fit("linear", x, y, n, x, y, n, True, 6)
        f2 = m.fit("linear", np.repeat(x,n,axis=0), long_y, np.ones(n.sum()), x, y, n, True, 6)
        np.testing.assert_allclose(f1(x),f2(x),atol=2e-8,rtol=0)
        self.assertLess(float(f1(x)[0]),0.2)
        self.assertGreater(float(f1(x)[-1]),0.76)
        # Intercept has no penalty, even for an uninformative input.
        f0 = m.fit("linear", x*0, y, n, x*0, y, n, True, 2)
        np.testing.assert_allclose(f0(x),k.sum()/n.sum(),atol=1e-10)

    def test_gradient_by_layer(self):
        rng = np.random.default_rng(766)
        x, w = self.x[:12], self.w[:12]
        w = w/w.sum()
        for binary in (False, True):
            p = m._initialize(4, 33, -0.25)
            y = rng.random(len(x))
            grads = m._gradient(p,x,y,w,binary)

            def objective():
                val = m._val(m._forward(p,x)[2], y, w, binary)
                cost = 0.5*m.L2*sum((z*z).sum() for z in p[::2])
                return cost + (val if binary else val/2)

            for layer, g in zip(p, grads):
                delta = rng.normal(size=layer.shape)
                delta /= np.linalg.norm(delta)
                eps = 1e-5
                origin = layer.copy()
                layer[:] = origin + eps*delta
                plus = objective()
                layer[:] = origin - eps*delta
                minus = objective()
                layer[:] = origin
                self.assertAlmostEqual(float(np.sum(g*delta)),float((plus-minus)/(2*eps)),places=8)

    def test_fit_and_repeat(self):
        for method in ("linear","mlp"):
            for binary in (False,True):
                fn,v = self.model(method,binary)
                again,_ = self.model(method,binary)
                p = fn(self.v)
                self.assertEqual(p.shape, (len(v),))
                self.assertLess(np.mean((v-p)**2),0.15*np.var(v))
                if binary:
                    self.assertTrue(((p>=0)&(p<=1)).all())
                np.testing.assert_array_equal(p, again(self.v))
                self.assertEqual(fn.steps,again.steps)
                self.assertTrue(1<=fn.steps<=fn.trained)
                if method=='mlp':
                    self.assertTrue(fn.trained==m.EPOCHS or fn.trained-fn.steps==m.PATIENCE)

    def test_validation_controls_stopping_and_restoration(self):
        y = self.x @ self.b
        reverse = -self.v @ self.b
        args = ("mlp", self.x, y, self.w, self.v, reverse, self.vw, False, 7)
        fit = m.fit(*args)
        self.assertLess(fit.trained, m.EPOCHS)
        self.assertEqual(fit.trained-fit.steps, m.PATIENCE)
        # Replaying exactly the retained epoch must give the same parameters.
        limit = m.EPOCHS
        try:
            m.EPOCHS = fit.steps
            refit = m.fit(*args)
        finally:
            m.EPOCHS = limit
        np.testing.assert_array_equal(fit(self.x), refit(self.x))

    def test_input_guards_and_weight_scale(self):
        x, v, w = self.x, self.v, self.w
        y = x @ self.b+31
        target = v @ self.b+31
        for method in ("linear","mlp"):
            original,_ = self.model(method)
            expanded = m.fit(method,np.vstack([x,x[0]]),np.r_[y,1e9],np.r_[3*w,0],
                             v,target,self.vw*7,False,13)
            np.testing.assert_allclose(original(v),expanded(v),atol=1e-10)
            with self.assertRaises(ValueError):
                original(v[:,:2])
            with self.assertRaises(ValueError):
                m.fit(method,x,y,w*0,v,target,self.vw,False,1)
            with self.assertRaises(ValueError):
                m.fit(method,x,y,w,v,target,self.vw,True,1)

    def test_catboost_dependency(self):
        if not m.HAS_CAT:
            with self.assertRaises(ImportError):
                self.model("catboost",True)
            return
        for binary in (False,True):
            fn,v = self.model("catboost",binary)
            p = fn(self.v)
            self.assertTrue(1<=fn.steps<=fn.trained<=240)
            self.assertLess(np.mean((p-v)**2),np.var(v))
            if binary:
                self.assertTrue(((p>=0)&(p<=1)).all())


if __name__=="__main__":
    print("CatBoost:", "available" if m.HAS_CAT else "dependency guard only, "+m.CAT_ERROR, flush=True)
    unittest.main(verbosity=2)
