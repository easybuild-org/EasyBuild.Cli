module internal EasyBuild.Cli.Suggest

let private maximumDistance = 2

/// The Levenshtein distance. It keeps only two rows of the table.
let distance (first: string) (second: string) : int =
    let mutable previous = Array.init (second.Length + 1) id
    let mutable current = Array.zeroCreate (second.Length + 1)

    for row in 1 .. first.Length do
        current.[0] <- row

        for column in 1 .. second.Length do
            let cost =
                if first.[row - 1] = second.[column - 1] then
                    0
                else
                    1

            current.[column] <-
                min
                    (min (previous.[column] + 1) (current.[column - 1] + 1))
                    (previous.[column - 1] + cost)

        let swap = previous
        previous <- current
        current <- swap

    previous.[second.Length]

let closest (candidates: string list) (input: string) : string option =
    let length = input.TrimStart('-').Length
    let mutable best = None
    // A short word needs a closer match: rm is not a typo of ls.
    let mutable bestDistance = min maximumDistance (max 1 (length / 2)) + 1

    for candidate in candidates do
        // The distance is never smaller than the difference in length.
        if abs (candidate.Length - input.Length) < bestDistance then
            let candidateDistance = distance input candidate

            if candidateDistance < bestDistance then
                best <- Some candidate
                bestDistance <- candidateDistance

    best
