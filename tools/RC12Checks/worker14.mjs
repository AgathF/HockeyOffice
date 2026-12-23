// One original per dispatch, same PID as the matrix controller. Each Study.exe also
// holds its own exclusive writer.lock. No publishing or changes to the game.
import {workerData as w} from 'node:worker_threads';
import {runtime,launch} from './store.mjs';
import assert from 'node:assert/strict';
const rt=runtime(w.bin,'four');
assert.deepEqual(rt.pin,w.pin);
launch(rt,w.dest,w.end,w.interval,w.accept,w.load);
