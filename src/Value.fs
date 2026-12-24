namespace EasyBuild.Cli

open System
open System.Globalization

/// The kind of path that shell completion offers for a value.
[<RequireQualifiedAccess>]
type ValueHint =
    /// Complete no paths.
    | Any
    /// Complete file paths.
    | File
    /// Complete directory paths.
    | Directory

/// The path to complete in the text that the user typed.
type internal PathCompletion =
    {
        /// The kind of path.
        Hint: ValueHint
        /// The typed text before the path. For <c>a.fs,src/ma</c> in a list of files, it is <c>a.fs,</c>.
        Prefix: string
    }

/// A text that completion offers.
type CompletionCandidate =
    {
        /// The text that the shell inserts.
        Label: string
        /// The description that the shell shows next to the label. It can be empty.
        Description: string
    }

/// Converts one raw token from the command line to a value of type <c>'T</c>.
///
/// Help, completion and error messages read the other fields.
[<NoComparison; NoEquality>]
type Value<'T> =
    internal
        {
            /// The name of the value in help, for example <c>&lt;INTEGER&gt;</c>.
            Placeholder: string
            /// Converts the raw text. An <c>Error</c> contains the message that the user sees.
            Parse: string -> Result<'T, string>
            /// Writes a value back as text. Help uses it to show a default value.
            Format: ('T -> string) option
            /// The accepted texts, when the list is closed. Completion offers them, and help shows them as possible values when the placeholder does not list them. <c>Cli.verify</c> reports an implicit value that is not in this list.
            Choices: string list
            /// The kind of path that completion offers.
            Hint: ValueHint
            /// Gives the path to complete in the typed text. Without it, completion uses <c>Hint</c> for the full text.
            PathCompletion: (string -> PathCompletion) option
            /// Gives completion candidates for the text that the user typed.
            Complete: (string -> CompletionCandidate list) option
            /// A short text that help shows in brackets after the description.
            Note: string option
            /// The mistakes in the definition of the value. <c>Cli.verify</c> reports them.
            Mistakes: string list
        }

[<RequireQualifiedAccess>]
type internal ValueCompletion =
    | Candidates of CompletionCandidate list
    | Path of PathCompletion

[<RequireQualifiedAccess>]
module internal ValueCompletion =

    // An exception must not reach the shell at each Tab.
    let private suggestions
        (complete: string -> CompletionCandidate list)
        (typed: string)
        : CompletionCandidate list
        =
        try
            complete typed
            |> List.filter (fun suggestion -> not (String.exists Char.IsControl suggestion.Label))
        with _ ->
            []

    let private startingWith (typed: string) (candidates: CompletionCandidate list) =
        candidates
        |> List.filter (fun candidate ->
            candidate.Label.StartsWith(typed, StringComparison.Ordinal)
        )

    let path
        (hint: ValueHint)
        (pathCompletion: (string -> PathCompletion) option)
        (typed: string)
        : PathCompletion
        =
        match pathCompletion with
        | Some pathCompletion -> pathCompletion typed
        | None ->
            {
                Hint = hint
                Prefix = ""
            }

    let complete
        (choices: string list)
        (complete: (string -> CompletionCandidate list) option)
        (hint: ValueHint)
        (pathCompletion: (string -> PathCompletion) option)
        (typed: string)
        : ValueCompletion
        =
        match choices, complete with
        | _ :: _, _ ->
            choices
            |> List.map (fun choice ->
                {
                    Label = choice
                    Description = ""
                }
            )
            |> startingWith typed
            |> ValueCompletion.Candidates
        | [], Some complete ->
            match suggestions complete typed |> startingWith typed with
            | [] -> ValueCompletion.Path(path hint pathCompletion typed)
            | candidates -> ValueCompletion.Candidates candidates
        | [], None -> ValueCompletion.Path(path hint pathCompletion typed)

    let withPathPrefix (head: string) (path: PathCompletion) : PathCompletion =
        { path with
            Prefix = head + path.Prefix
        }

    let prefixed (head: string) (completion: ValueCompletion) : ValueCompletion =
        match completion with
        | ValueCompletion.Candidates candidates ->
            candidates
            |> List.map (fun candidate ->
                { candidate with
                    Label = head + candidate.Label
                }
            )
            |> ValueCompletion.Candidates
        | ValueCompletion.Path path -> ValueCompletion.Path(withPathPrefix head path)

    let candidates (completion: ValueCompletion) : CompletionCandidate list =
        match completion with
        | ValueCompletion.Candidates candidates -> candidates
        | ValueCompletion.Path _ -> []

/// Functions to create and combine values.
[<RequireQualifiedAccess>]
module Value =

    /// <summary>
    /// Creates a value from a placeholder and a parse function.
    ///
    /// The parse function returns <c>Error message</c> for text that it does not accept.
    /// Start the message with the raw text in quotes, for example <c>'abc' is not a port</c>.
    /// </summary>
    /// <param name="placeholder">The name of the value in help, for example <c>&lt;PORT&gt;</c>.</param>
    /// <param name="parse">The function that converts the raw text.</param>
    let create (placeholder: string) (parse: string -> Result<'T, string>) : Value<'T> =
        {
            Placeholder = placeholder
            Parse = parse
            Format = None
            Choices = []
            Hint = ValueHint.Any
            PathCompletion = None
            Complete = None
            Note = None
            Mistakes = []
        }

    /// <summary>
    /// Sets the function that writes a value as text. Help uses it to show a default value.
    /// </summary>
    /// <param name="format">The function that writes a value as text.</param>
    /// <param name="value">The value.</param>
    let withFormat (format: 'T -> string) (value: Value<'T>) : Value<'T> =
        { value with
            Format = Some format
        }

    /// <summary>
    /// Sets the name of the value in help.
    /// </summary>
    /// <param name="placeholder">The name of the value in help.</param>
    /// <param name="value">The value.</param>
    let withPlaceholder (placeholder: string) (value: Value<'T>) : Value<'T> =
        { value with
            Placeholder = placeholder
        }

    /// <summary>
    /// Sets the kind of path that completion offers.
    /// </summary>
    /// <param name="hint">The kind of path.</param>
    /// <param name="value">The value.</param>
    let withHint (hint: ValueHint) (value: Value<'T>) : Value<'T> =
        { value with
            Hint = hint
            PathCompletion =
                value.PathCompletion
                |> Option.map (fun pathCompletion typed ->
                    { pathCompletion typed with
                        Hint = hint
                    }
                )
        }

    /// <summary>
    /// Sets a text that help shows in brackets after the description of the option or argument.
    /// </summary>
    /// <param name="note">The text in brackets.</param>
    /// <param name="value">The value.</param>
    let withNote (note: string) (value: Value<'T>) : Value<'T> =
        { value with
            Note = Some note
        }

    /// <summary>
    /// Sets a function that gives completion candidates, with their descriptions, for the text that the user typed.
    ///
    /// Completion does not use the function when the value has choices. bash shows no descriptions.
    /// </summary>
    /// <param name="complete">The function that receives the typed text and gives the candidates.</param>
    /// <param name="value">The value.</param>
    let withCompletionCandidates
        (complete: string -> CompletionCandidate list)
        (value: Value<'T>)
        : Value<'T>
        =
        { value with
            Complete = Some complete
        }

    /// <summary>
    /// Sets a function that gives completion candidates for the text that the user typed.
    ///
    /// Completion does not use the function when the value has choices. To show a description next to each candidate, use <c>Value.withCompletionCandidates</c>.
    /// </summary>
    /// <param name="complete">The function that receives the typed text and gives the candidates.</param>
    /// <param name="value">The value.</param>
    let withCompletion (complete: string -> string list) (value: Value<'T>) : Value<'T> =
        withCompletionCandidates
            (complete
             >> List.map (fun label ->
                 {
                     Label = label
                     Description = ""
                 }
             ))
            value

    /// <summary>
    /// Transforms the parsed value with a function that can fail. An <c>Error</c> contains the message that the user sees.
    ///
    /// The result has no format function. Use <c>Value.withFormat</c> to set it again.
    /// </summary>
    /// <param name="mapping">The function that transforms the result, or gives <c>Error message</c> for a wrong value.</param>
    /// <param name="value">The value.</param>
    let tryMap (mapping: 'T -> Result<'U, string>) (value: Value<'T>) : Value<'U> =
        {
            Placeholder = value.Placeholder
            Parse = value.Parse >> Result.bind mapping
            Format = None
            Choices = value.Choices
            Hint = value.Hint
            PathCompletion = value.PathCompletion
            Complete = value.Complete
            Note = value.Note
            Mistakes = value.Mistakes
        }

    /// <summary>
    /// Transforms the parsed value.
    ///
    /// The result has no format function. Use <c>Value.withFormat</c> to set it again.
    /// </summary>
    /// <param name="mapping">The function that transforms the result.</param>
    /// <param name="value">The value.</param>
    let map (mapping: 'T -> 'U) (value: Value<'T>) : Value<'U> = tryMap (mapping >> Ok) value

    /// <summary>
    /// Adds a check after the parse function. An <c>Error</c> contains the message that the user sees.
    /// </summary>
    /// <param name="check">The function that gives <c>Error message</c> for a wrong value.</param>
    /// <param name="value">The value.</param>
    let validate (check: 'T -> Result<'T, string>) (value: Value<'T>) : Value<'T> =
        { value with
            Parse = value.Parse >> Result.bind check
        }

    /// <summary>
    /// Writes a value as text with the format function of <c>value</c>. Without one, it uses <c>string</c>.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <param name="item">The value to write.</param>
    let format (value: Value<'T>) (item: 'T) : string =
        match value.Format with
        | Some format -> format item
        | None -> string item

    /// <summary>
    /// Accepts one key of a list and gives the value of that key.
    ///
    /// Option help shows up to four keys in the placeholder, and shows more keys as possible values. Argument help shows them as possible values. Completion offers them.
    ///
    /// <c>Cli.verify</c> reports an empty list or duplicate keys.
    /// </summary>
    /// <param name="items">The keys and their values.</param>
    let choice (items: (string * 'T) list) : Value<'T> =
        let keys = items |> List.map fst
        let keyList = String.Join(", ", keys)

        let closestUnique (pairs: (string * string) list) (input: string) =
            let maximumDistance = min 2 (max 1 (input.Length / 2))
            let mutable best = None
            let mutable bestDistance = maximumDistance + 1
            let mutable ambiguous = false

            for comparable, original in pairs do
                if abs (comparable.Length - input.Length) <= bestDistance then
                    let candidateDistance = Suggest.distance input comparable

                    if candidateDistance < bestDistance then
                        best <- Some original
                        bestDistance <- candidateDistance
                        ambiguous <- false
                    elif
                        candidateDistance = bestDistance && best.IsSome && best <> Some original
                    then
                        ambiguous <- true

            if ambiguous then
                None
            else
                best

        let suggest (raw: string) =
            if raw = "" then
                None
            else
                let lower = raw.ToLowerInvariant()

                match keys |> List.filter (fun key -> key.ToLowerInvariant() = lower) with
                | [ key ] -> Some key
                | _ :: _ -> None
                | [] ->
                    let exactPairs = keys |> List.map (fun key -> key, key)

                    closestUnique exactPairs raw
                    |> Option.orElseWith (fun () ->
                        let lowerPairs = keys |> List.map (fun key -> key.ToLowerInvariant(), key)
                        closestUnique lowerPairs lower
                    )

        let parse raw =
            match items |> List.tryFind (fun (key, _) -> key = raw) with
            | Some(_, item) -> Ok item
            | None ->
                match suggest raw with
                | Some suggestion ->
                    Error $"'{raw}' is not one of: {keyList}; did you mean '{suggestion}'?"
                | None -> Error $"'{raw}' is not one of: {keyList}"

        // '=' would add an equality constraint on 'T.
        let comparer = Collections.Generic.EqualityComparer<'T>.Default

        let format item =
            match
                items |> List.tryFind (fun (_, candidate) -> comparer.Equals(candidate, item))
            with
            | Some(key, _) -> key
            | None -> string item

        let mistakes =
            if List.isEmpty items then
                [ "the choice list is empty" ]
            else
                keys
                |> List.countBy id
                |> List.choose (fun (key, count) ->
                    if count > 1 then
                        Some $"choice '{key}' is defined more than once"
                    else
                        None
                )

        let placeholder =
            if keys.IsEmpty || keys.Length > 4 then
                "<VALUE>"
            else
                "<" + String.Join("|", keys) + ">"

        { create placeholder parse with
            Format = Some format
            Choices = keys
            Mistakes = mistakes
        }

    let private completionOf (value: Value<'T>) (typed: string) : ValueCompletion =
        ValueCompletion.complete value.Choices value.Complete value.Hint value.PathCompletion typed

    let private pathOf (value: Value<'T>) (typed: string) : PathCompletion =
        ValueCompletion.path value.Hint value.PathCompletion typed

    let private hasCandidates (value: Value<'T>) =
        not value.Choices.IsEmpty || value.Complete.IsSome

    let private noteWithChoices (value: Value<'T>) : string option =
        let hiddenChoices =
            if
                value.Choices.IsEmpty
                || value.Placeholder = "<" + String.Join("|", value.Choices) + ">"
            then
                None
            else
                Some("possible values: " + String.Join(", ", value.Choices))

        match value.Note, hiddenChoices with
        | Some note, Some choices -> Some(note + ", " + choices)
        | Some note, None -> Some note
        | None, choices -> choices

    /// <summary>
    /// Splits one token at <c>separator</c> and parses each part with <c>item</c>.
    ///
    /// An empty token gives an empty list. Completion completes the part after the last separator.
    /// Help shows the note of <c>item</c> as <c>each: note</c>, with the possible values that its placeholder leaves out.
    /// </summary>
    /// <param name="separator">The character between the parts.</param>
    /// <param name="item">The value of each part.</param>
    let list (separator: char) (item: Value<'T>) : Value<'T list> =
        let separatorText = String(separator, 1)

        let parse (raw: string) =
            if raw = "" then
                Ok []
            else
                raw.Split separator
                |> List.ofArray
                |> List.fold
                    (fun state part ->
                        match state with
                        | Error _ -> state
                        | Ok items -> item.Parse part |> Result.map (fun parsed -> parsed :: items)
                    )
                    (Ok [])
                |> Result.map List.rev

        let split (typed: string) =
            // "a,b,c" gives "a,b," and "c": only the last item is completed.
            match typed.LastIndexOf separator with
            | -1 -> "", typed
            | index -> typed.Substring(0, index + 1), typed.Substring(index + 1)

        let complete (typed: string) =
            let head, last = split typed

            completionOf item last
            |> ValueCompletion.prefixed head
            |> ValueCompletion.candidates

        {
            Placeholder = item.Placeholder + separatorText + "..."
            Parse = parse
            Format = Some(fun items -> String.Join(separatorText, items |> List.map (format item)))
            Choices = []
            Hint = item.Hint
            PathCompletion =
                Some(fun typed ->
                    let head, last = split typed
                    pathOf item last |> ValueCompletion.withPathPrefix head
                )
            Complete =
                if hasCandidates item then
                    Some complete
                else
                    None
            Note = noteWithChoices item |> Option.map (fun note -> "each: " + note)
            Mistakes = item.Mistakes
        }

    /// <summary>
    /// Splits one token at the first <c>separator</c> and parses the two parts.
    ///
    /// The placeholder joins the placeholders of the two parts, for example <c>&lt;KEY&gt;=&lt;INTEGER&gt;</c>.
    /// A key of <c>Value.string</c> shows <c>&lt;KEY&gt;</c>.
    /// Completion completes the key, then the value after the separator. Help shows the notes of the two parts, with the possible values that their placeholders leave out.
    /// </summary>
    /// <param name="separator">The character between the key and the value.</param>
    /// <param name="key">The value of the key.</param>
    /// <param name="value">The value of the value part.</param>
    let keyValue
        (separator: char)
        (key: Value<'Key>)
        (value: Value<'Value>)
        : Value<'Key * 'Value>
        =
        let separatorText = String(separator, 1)

        let parse (raw: string) =
            match raw.IndexOf separator with
            | index when index > 0 ->
                match key.Parse(raw.Substring(0, index)), value.Parse(raw.Substring(index + 1)) with
                | Ok parsedKey, Ok parsedValue -> Ok(parsedKey, parsedValue)
                | Error reason, _
                | _, Error reason -> Error reason
            | _ -> Error $"'{raw}' is not in the form KEY{separatorText}VALUE"

        let keyPlaceholder =
            if key.Placeholder = "<VALUE>" then
                "<KEY>"
            else
                key.Placeholder

        let split (typed: string) =
            // "KEY=a=b" gives "KEY=" and "a=b": the first separator ends the key.
            match typed.IndexOf separator with
            | -1 -> None
            | index -> Some(typed.Substring(0, index + 1), typed.Substring(index + 1))

        let note =
            [
                noteWithChoices key |> Option.map (fun note -> $"{keyPlaceholder}: {note}")
                noteWithChoices value |> Option.map (fun note -> $"{value.Placeholder}: {note}")
            ]
            |> List.choose id

        { create (keyPlaceholder + separatorText + value.Placeholder) parse with
            Format =
                Some(fun (parsedKey, parsedValue) ->
                    format key parsedKey + separatorText + format value parsedValue
                )
            Hint = value.Hint
            PathCompletion =
                Some(fun typed ->
                    match split typed with
                    | None -> pathOf key typed
                    | Some(head, rest) -> pathOf value rest |> ValueCompletion.withPathPrefix head
                )
            Complete =
                if hasCandidates key || hasCandidates value then
                    Some(fun typed ->
                        match split typed with
                        | None ->
                            completionOf key typed
                            |> ValueCompletion.candidates
                            |> List.map (fun candidate ->
                                { candidate with
                                    Label = candidate.Label + separatorText
                                }
                            )
                        | Some(head, rest) ->
                            completionOf value rest
                            |> ValueCompletion.prefixed head
                            |> ValueCompletion.candidates
                    )
                else
                    None
            Note =
                if note.IsEmpty then
                    None
                else
                    Some(String.Join(", ", note))
            Mistakes = key.Mistakes @ value.Mistakes
        }

    /// <summary>
    /// Rejects values that are smaller than <c>minimum</c> or larger than <c>maximum</c>. Help shows the range after the note of <c>value</c>.
    ///
    /// <c>Cli.verify</c> reports a <c>minimum</c> that is larger than <c>maximum</c>.
    /// </summary>
    /// <param name="minimum">The smallest accepted value.</param>
    /// <param name="maximum">The largest accepted value.</param>
    /// <param name="value">The value.</param>
    let between (minimum: 'T) (maximum: 'T) (value: Value<'T>) : Value<'T> =
        let range = $"between {format value minimum} and {format value maximum}"

        { value with
            Parse =
                fun raw ->
                    value.Parse raw
                    |> Result.bind (fun parsed ->
                        if parsed < minimum || parsed > maximum then
                            Error $"'{raw}' is not {range}"
                        else
                            Ok parsed
                    )
            Note =
                match value.Note with
                | Some note -> Some $"{note}, {range}"
                | None -> Some range
            Mistakes =
                if minimum > maximum then
                    value.Mistakes
                    @ [
                        $"the minimum {format value minimum} is larger than the maximum {format value maximum}"
                    ]
                else
                    value.Mistakes
        }

    /// Parses a duration as amounts with units: <c>ms</c>, <c>s</c>, <c>m</c>, <c>h</c> and <c>d</c>.
    ///
    /// Examples: <c>500ms</c>, <c>30s</c>, <c>1h30m</c>, <c>2d</c>.
    let duration: Value<TimeSpan> =
        let unitLength (unit: string) =
            match unit with
            | "ms" -> Some 1L
            | "s" -> Some 1000L
            | "m" -> Some 60_000L
            | "h" -> Some 3_600_000L
            | "d" -> Some 86_400_000L
            | _ -> None

        // The milliseconds in TimeSpan.MaxValue: one millisecond is 10,000 ticks.
        let maximum = Int64.MaxValue / 10_000L

        let parse (raw: string) =
            let invalid = Error $"'{raw}' is not a duration, such as 30s, 5m or 1h30m"

            // Reads one number and its unit: 1h, then 30m.
            let rec loop (index: int) (total: int64) =
                if index = raw.Length then
                    Ok(TimeSpan.FromMilliseconds(Operators.float total))
                else
                    let mutable numberEnd = index

                    while numberEnd < raw.Length && Char.IsDigit raw.[numberEnd] do
                        numberEnd <- numberEnd + 1

                    let mutable unitEnd = numberEnd

                    while unitEnd < raw.Length && Char.IsLetter raw.[unitEnd] do
                        unitEnd <- unitEnd + 1

                    match
                        Int64.TryParse(raw.Substring(index, numberEnd - index)),
                        unitLength (raw.Substring(numberEnd, unitEnd - numberEnd))
                    with
                    | (true, amount), Some length when
                        numberEnd > index && amount <= (maximum - total) / length
                        ->
                        loop unitEnd (total + amount * length)
                    | _ -> invalid

            if raw = "" then
                invalid
            else
                loop 0 0L

        let formatDuration (span: TimeSpan) =
            let parts =
                [
                    span.Days, "d"
                    span.Hours, "h"
                    span.Minutes, "m"
                    span.Seconds, "s"
                    span.Milliseconds, "ms"
                ]
                |> List.filter (fun (amount, _) -> amount > 0)
                |> List.map (fun (amount, unit) -> amount.ToString() + unit)

            match parts with
            | [] -> "0s"
            | parts -> String.Join("", parts)

        create "<DURATION>" parse |> withFormat formatDuration

    /// Parses an absolute URI.
    let uri: Value<Uri> =
        let parse (raw: string) =
            // .NET on Unix reads a rooted path as a file URI, JavaScript does not.
            let isRootedPath = raw.StartsWith "/" || raw.StartsWith "\\"

            match Uri.TryCreate(raw, UriKind.Absolute) with
            | true, uri when not isRootedPath -> Ok uri
            | _ -> Error $"'{raw}' is not an absolute URI"

        create "<URI>" parse |> withFormat (fun (uri: Uri) -> uri.OriginalString)

    /// Parses a GUID.
    let guid: Value<Guid> =
        let parse (raw: string) =
            match Guid.TryParse raw with
            | true, guid -> Ok guid
            | false, _ -> Error $"'{raw}' is not a GUID"

        create "<GUID>" parse |> withFormat (fun (guid: Guid) -> guid.ToString())

    /// Accepts any text.
    let string: Value<string> = create "<VALUE>" Ok |> withFormat id

    /// Accepts any text. Completion offers file paths.
    let file: Value<string> =
        create "<FILE>" Ok |> withFormat id |> withHint ValueHint.File

    /// Accepts any text. Completion offers directory paths.
    let directory: Value<string> =
        create "<DIRECTORY>" Ok |> withFormat id |> withHint ValueHint.Directory

    /// Parses a 32-bit integer.
    let int: Value<int> =
        let parse (raw: string) =
#if FABLE_COMPILER
            match Int32.TryParse raw with
#else
            match Int32.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture) with
#endif
            | true, number -> Ok number
            | false, _ -> Error $"'{raw}' is not an integer"

        let formatNumber (number: int) =
            number.ToString(CultureInfo.InvariantCulture)

        create "<INTEGER>" parse |> withFormat formatNumber

    /// Parses a 64-bit integer.
    let int64: Value<int64> =
        let parse (raw: string) =
#if FABLE_COMPILER
            match Int64.TryParse raw with
#else
            match Int64.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture) with
#endif
            | true, number -> Ok number
            | false, _ -> Error $"'{raw}' is not an integer"

        let formatNumber (number: int64) =
            number.ToString(CultureInfo.InvariantCulture)

        create "<INTEGER>" parse |> withFormat formatNumber

    /// Parses a decimal number, for example <c>1.5</c>, <c>-2</c> or <c>1e3</c>.
    ///
    /// The decimal separator is always <c>.</c>, on all cultures. The parser rejects <c>NaN</c> and infinity.
    let float: Value<float> =
        // Double.TryParse does not accept the same text on .NET and JavaScript.
        let isDecimalNumber (raw: string) =
            let digits (index: int) =
                let mutable last = index

                while last < raw.Length && Char.IsDigit raw.[last] do
                    last <- last + 1

                last

            let sign (index: int) =
                if index < raw.Length && (raw.[index] = '-' || raw.[index] = '+') then
                    index + 1
                else
                    index

            let integerStart = sign 0
            let integerEnd = digits integerStart

            let fractionEnd =
                if integerEnd < raw.Length && raw.[integerEnd] = '.' then
                    digits (integerEnd + 1)
                else
                    integerEnd

            let hasDigits = integerEnd > integerStart || fractionEnd > integerEnd + 1

            let exponentEnd =
                if
                    fractionEnd < raw.Length && (raw.[fractionEnd] = 'e' || raw.[fractionEnd] = 'E')
                then
                    let exponentStart = sign (fractionEnd + 1)
                    let exponentEnd = digits exponentStart

                    if exponentEnd > exponentStart then
                        exponentEnd
                    else
                        -1
                else
                    fractionEnd

            hasDigits && exponentEnd = raw.Length

        let tryParse (raw: string) =
#if FABLE_COMPILER
            Double.TryParse raw
#else
            Double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture)
#endif

        let parse (raw: string) =
            match isDecimalNumber raw, tryParse raw with
            | true, (true, number) when not (Double.IsInfinity number) -> Ok number
            | _ -> Error $"'{raw}' is not a number"

        let formatNumber (number: float) =
            number.ToString(CultureInfo.InvariantCulture)

        create "<NUMBER>" parse |> withFormat formatNumber
