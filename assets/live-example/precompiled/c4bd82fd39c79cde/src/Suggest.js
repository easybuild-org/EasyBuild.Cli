
import { item, setItem, initialize } from "fable-library-js/Array.js";
import { max, min } from "fable-library-js/Double.js";
import { trimStart } from "fable-library-js/String.js";
import { disposeSafe, getEnumerator } from "fable-library-js/Util.js";

const maximumDistance = 2;

/**
 * The Levenshtein distance. It keeps only two rows of the table.
 */
export function distance(first, second) {
    let previous = initialize(second.length + 1, (x) => (x | 0), Int32Array);
    let current = new Int32Array(second.length + 1);
    for (let row = 1; row <= first.length; row++) {
        setItem(current, 0, row | 0);
        for (let column = 1; column <= second.length; column++) {
            const cost = ((first[row - 1] === second[column - 1]) ? 0 : 1) | 0;
            setItem(current, column, min(min(item(column, previous) + 1, item(column - 1, current) + 1), item(column - 1, previous) + cost) | 0);
        }
        const swap = previous;
        previous = current;
        current = swap;
    }
    return item(second.length, previous) | 0;
}

export function closest(candidates, input) {
    let best = undefined;
    let bestDistance = min(maximumDistance, max(1, ~~(trimStart(input, "-").length / 2))) + 1;
    const enumerator = getEnumerator(candidates);
    try {
        while (enumerator["System.Collections.IEnumerator.MoveNext"]()) {
            const candidate = enumerator["System.Collections.Generic.IEnumerator`1.get_Current"]();
            if (Math.abs(candidate.length - input.length) < bestDistance) {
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

