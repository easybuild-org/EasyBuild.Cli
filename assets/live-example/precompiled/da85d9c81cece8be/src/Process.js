
import { OperationCanceledException } from "fable-library-js/AsyncBuilder.js";

/**
 * A blocking wait puts the cancellation in an <c>AggregateException</c>.
 */
export function isCancellation(error_mut) {
    isCancellation:
    while (true) {
        const error = error_mut;
        if (error instanceof OperationCanceledException) {
            return true;
        }
        else if ((error == null) ? true : (error.innerException == null)) {
            return false;
        }
        else {
            error_mut = error.innerException;
            continue isCancellation;
        }
        break;
    }
}

export function describe(full, error) {
    return ((full && error?.stack) || (error?.message ?? String(error)));
}

export function exitNow(code) {
    process.exit(code);
}

/**
 * Stops the process after the delay. The result cancels the stop.
 */
export function exitAfter(delay, code) {
    const timer = setTimeout(() => process.exit(code), delay);
    return () => {
        clearTimeout(timer);
    };
}

/**
 * Calls <c>action</c> on Ctrl+C instead of stopping the process. The result removes the listener.
 */
export function onInterrupt(action) {
    const listener = () => action();
    process.on('SIGINT', listener);
    return () => {
        process.off('SIGINT', listener);
    };
}

/**
 * Gives the exit code of the run. On JavaScript, which cannot wait, it sets the exit code of the process later.
 */
export function waitFor(cleanUp, failure, run) {
    const keepAlive = setInterval(() => {}, 2147483647);
    run.finally(() => { clearInterval(keepAlive); cleanUp(); }).then(
            (code) => { process.exitCode = code; },
            (error) => { console.error(error); process.exitCode = failure; });
    return 0;
}

