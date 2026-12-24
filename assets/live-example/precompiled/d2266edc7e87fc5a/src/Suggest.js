
import { arrayItem, arraySetItem, checkNonNegativeCount, initialize } from "fable-library-js/Array.js";
import { trimStart, getCharAtIndex } from "fable-library-js/String.js";
import { max, min } from "fable-library-js/Double.js";
import { disposeSafe, getEnumerator } from "fable-library-js/Util.js";
import { abs } from "fable-library-js/Int32.js";

const maximumDistance = 2;

/**
 * The Levenshtein distance. It keeps only two rows of the table.
 */
export function distance(first, second) {
    let previous = initialize((second.length + 1) | 0, (x) => (x | 0), Int32Array);
    let current = new Int32Array(checkNonNegativeCount((second.length + 1) | 0));
    for (let row = 1; row <= first.length; row++) {
        arraySetItem(current, 0, row | 0);
        for (let column = 1; column <= second.length; column++) {
            const cost = ((getCharAtIndex(first, (row - 1) | 0) === getCharAtIndex(second, (column - 1) | 0)) ? 0 : 1) | 0;
            arraySetItem(current, column, min(min(((previous[column] ?? arrayItem(column, previous)) + 1) | 0, (arrayItem((column - 1) | 0, current) + 1) | 0), (arrayItem((column - 1) | 0, previous) + cost) | 0) | 0);
        }
        const swap = previous;
        previous = current;
        current = swap;
    }
    return arrayItem(second.length, previous) | 0;
}

export function closest(candidates, input) {
    let best = undefined;
    let bestDistance = (min(maximumDistance, max(1, ~~(trimStart(input, "-").length / 2))) + 1) | 0;
    const enumerator = getEnumerator(candidates);
    try {
        while (enumerator["System.Collections.IEnumerator.MoveNext"]()) {
            const candidate = enumerator["System.Collections.Generic.IEnumerator`1.get_Current"]();
            if (abs((candidate.length - input.length) | 0, 32) < bestDistance) {
                const candidateDistance = distance(input, candidate) | 0;
                if (candidateDistance < bestDistance) {
                    best = candidate;
                    bestDistance = (candidateDistance | 0);
                }
            }
        }
    }
    finally {
        disposeSafe(enumerator);
    }
    return best;
}

