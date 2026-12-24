/// The terminal of the live examples.
[<RequireQualifiedAccess>]
module Terminal

open System
open FSharp.Reflection
open EasyBuild.Cli
open Fable.Ripple
open Fable.Ripple.Dom
open Fable.Core.JsInterop
open Glutinum

open type Glutinum.Web.Exports

/// Splits a command line into words. The last word is empty when the line ends with a space.
let private splitWords (line: string) : string list =
    let words = ResizeArray<string>()
    let mutable current = ""
    let mutable quote = None

    for character in line do
        match quote with
        | Some opening when opening = character -> quote <- None
        | Some _ -> current <- current + string character
        | None when character = '"' || character = '\'' -> quote <- Some character
        | None when character = ' ' ->
            words.Add current
            current <- ""
        | None -> current <- current + string character

    words.Add current

    let last = words.Count - 1

    words
    |> List.ofSeq
    |> List.indexed
    |> List.filter (fun (index, word) -> word <> "" || index = last)
    |> List.map snd

// TextStyle functions give text, so control characters mark the CSS class and its text.
let private classStart = '\u0001'
let private textStart = '\u0002'
let private textEnd = '\u0003'

let private mark (cssClass: string) (text: string) : string =
    $"{classStart}{cssClass}{textStart}{text}{textEnd}"

let private style: TextStyle =
    {
        Heading = mark "heading"
        Label = mark "label"
        Error = mark "error"
        Warning = mark "warning"
        Pointer = mark "pointer"
        Hint = mark "hint"
    }

// Fable erases tuples and options, so sprintf "%A" does not write them as F#.
let rec private format (valueType: Type) (value: obj) : string =
    let generic (name: string) =
        valueType.IsGenericType
        && valueType.FullName.StartsWith($"Microsoft.FSharp.%s{name}`1", StringComparison.Ordinal)

    let argument () = valueType.GetGenericArguments().[0]

    let nested (valueType: Type) (value: obj) =
        let text = format valueType value

        if text.Contains " " && not ("([{\"".Contains text.[0]) then
            "(" + text + ")"
        else
            text

    if valueType = typeof<unit> then
        "()"
    elif valueType = typeof<string> then
        "\"" + string value + "\""
    elif valueType = typeof<bool> then
        if unbox value then
            "true"
        else
            "false"
    elif generic "Core.FSharpOption" then
        match unbox<obj option> value with
        | Some value -> "Some " + nested (argument ()) value
        | None -> "None"
    elif generic "Collections.FSharpList" then
        let items = unbox<obj list> value |> List.map (format (argument ()))

        if items.IsEmpty then
            "[]"
        else
            "[ " + String.concat "; " items + " ]"
    elif FSharpType.IsTuple valueType then
        FSharpType.GetTupleElements valueType
        |> Array.mapi (fun index itemType ->
            format itemType (FSharpValue.GetTupleField(value, index))
        )
        |> String.concat ", "
        |> sprintf "(%s)"
    elif FSharpType.IsRecord valueType then
        FSharpType.GetRecordFields valueType
        |> Array.map (fun field ->
            $"  {field.Name} = {format field.PropertyType (FSharpValue.GetRecordField(value, field))}"
        )
        |> String.concat "\n"
        |> sprintf "{\n%s\n}"
    elif FSharpType.IsUnion valueType then
        let case, fields = FSharpValue.GetUnionFields(value, valueType)
        let types = case.GetFields() |> Array.map _.PropertyType

        match fields with
        | [||] -> case.Name
        | [| field |] -> case.Name + " " + nested types.[0] field
        | _ -> case.Name + "(" + (Array.map2 format types fields |> String.concat ", ") + ")"
    else
        string value

/// The types that the CLI gives.
type ResultTypes =
    {
        Globals: Type
        Command: Type
    }

let private evaluate
    (types: ResultTypes)
    (environment: Map<string, string>)
    (cli: Cli<'Globals, 'Command>)
    (line: string)
    (width: int)
    : string
    =
    let arguments = splitWords line |> List.filter (fun word -> word <> "")

    match Cli.verify cli with
    | _ :: _ as problems ->
        problems
        |> List.map (fun problem ->
            style.Error "error:" + " " + CliProblem.message cli.Name problem
        )
        |> String.concat "\n"
    | [] ->
        match Cli.parse environment.TryFind arguments cli with
        | Ok(CliResult.Parsed(globals, command, _)) ->
            let parsed = style.Hint "Parsed " + format types.Command (box command)

            if types.Globals = typeof<unit> then
                parsed
            else
                parsed
                + "\n"
                + style.Hint "Global options "
                + format types.Globals (box globals)
        | Ok(CliResult.ShowHelp(path, detail)) ->
            Help.page cli detail path |> Help.renderWith style (Some width)
        | Ok(CliResult.ShowVersion version) -> version
        | Ok(CliResult.ShowCompletionScript(shell, name)) -> Completion.script shell name
        | Ok(CliResult.Complete words) -> Completion.complete cli words |> Completion.render
        | Error errors -> Report.create cli arguments errors |> Report.renderWith style

let private files: string list =
    [
        "App.fsproj"
        "README.md"
        "docs/index.md"
        "docs/guide/install.md"
        "src/Main.fs"
        "src/Server.fs"
        "tests/Tests.fs"
        "tests/Tests.fsproj"
    ]

/// The files and directories that start with the typed path. The name of a directory ends with <c>/</c>.
let private completePath (onlyDirectories: bool) (typed: string) : string list =
    let parent = typed.Substring(0, typed.LastIndexOf '/' + 1)

    files
    |> List.filter (fun file -> file.StartsWith(parent, StringComparison.Ordinal))
    |> List.map (fun file ->
        match file.IndexOf('/', parent.Length) with
        | -1 -> file
        | index -> file.Substring(0, index + 1)
    )
    |> List.distinct
    |> List.filter (fun path ->
        path.StartsWith(typed, StringComparison.Ordinal)
        && (not onlyDirectories || path.EndsWith '/')
    )

let private complete (cli: Cli<'Globals, 'Command>) (line: string) : string list =
    let words = splitWords line
    let result = Completion.complete cli words

    let paths onlyDirectories =
        let word = List.last words

        if word.StartsWith(result.PathPrefix, StringComparison.Ordinal) then
            word.Substring result.PathPrefix.Length
            |> completePath onlyDirectories
            |> List.map (fun path -> result.PathPrefix + path)
        else
            []

    let labels = result.Candidates |> List.map _.Label

    match result.Directive with
    | CompletionDirective.NoFiles -> labels
    | CompletionDirective.Directories -> labels @ paths true
    | CompletionDirective.Files
    | CompletionDirective.Default -> labels @ paths false

/// The elements of a text that <c>mark</c> made.
let private markedText (text: string) : DomItem list =
    text.Split classStart
    |> List.ofArray
    |> List.collect (fun part ->
        match part.Split(textStart, textEnd) with
        | [| cssClass; text; after |] ->
            [
                Html.span
                    [
                        attr.className cssClass
                        Html.text text
                    ]
                Html.text after
            ]
        | _ -> [ Html.text part ]
    )

/// The number of characters that fit on a line of the element.
let private columns (element: Web.HTMLElement) : int =
    let sample = 100
    let probe = document.createElement "span"
    probe.textContent <- String('0', sample)
    element.appendChild probe |> ignore
    let characterWidth = probe.getBoundingClientRect().width / float sample
    element.removeChild probe |> ignore
    max 40 (int (float element.clientWidth / characterWidth) - 1)

let rec private commonPrefix (words: string list) : string =
    match words with
    | [] -> ""
    | [ word ] -> word
    | first :: second :: others ->
        let length =
            Seq.zip first second
            |> Seq.takeWhile (fun (left, right) -> left = right)
            |> Seq.length

        commonPrefix (first.Substring(0, length) :: others)

/// Adds a space after a complete word. The user can continue the path of a directory.
let private finishWord (line: string) : string =
    if line.EndsWith '/' then
        line
    else
        line + " "

/// Replaces the last word of the line. A single candidate is a complete word.
let private completeLine (line: string) (candidates: string list) : string =
    let start = line.LastIndexOf ' ' + 1
    let prefix = commonPrefix candidates

    if prefix.Length < line.Length - start then
        line
    elif candidates.Length = 1 then
        finishWord (line.Substring(0, start) + prefix)
    else
        line.Substring(0, start) + prefix

/// The suggestions for the last word of the line.
type private Suggestions =
    {
        /// The line before the user selects a word.
        Line: string
        Words: string list
        Selected: int option
    }

/// Selects the suggestion at <c>step</c> from the current one, and continues at the other end of the list.
let private select (step: int) (suggestions: Suggestions) : Suggestions =
    let count = suggestions.Words.Length

    let index =
        match suggestions.Selected with
        | Some index -> (index + step + count) % count
        | None when step > 0 -> 0
        | None -> count - 1

    { suggestions with
        Selected = Some index
    }

/// The line with the selected suggestion as its last word.
let private selectedLine (suggestions: Suggestions) : string =
    match suggestions.Selected with
    | Some index ->
        let start = suggestions.Line.LastIndexOf ' ' + 1
        suggestions.Line.Substring(0, start) + suggestions.Words.[index]
    | None -> suggestions.Line

let private suggestionList (suggestions: Suggestions option) : DomItem =
    match suggestions with
    | None -> Html.none
    | Some suggestions ->
        Html.div
            [
                for index, word in List.indexed suggestions.Words do
                    Html.span
                        [
                            if suggestions.Selected = Some index then
                                attr.className "selected"
                            Html.text word
                        ]
            ]

let private keyHelp: (string * string) list =
    [
        "Tab", "complete, next"
        "Shift+Tab", "previous"
        "Enter", "accept, run"
        "Escape", "cancel"
    ]

let private view
    (types: ResultTypes)
    (environment: Map<string, string>)
    (examples: string list)
    (cli: Cli<'Globals, 'Command>)
    ()
    : DomItem
    =
    let firstLine = examples |> List.tryHead |> Option.defaultValue ""
    let line = Var.create firstLine
    let executedLine = Var.create firstLine
    let suggestions: Var<Suggestions option> = Var.create None
    let width = Var.create 80
    let output = Signal.map2 (evaluate types environment cli) executedLine width
    let input: Web.HTMLElement option ref = ref None

    let write (text: string) =
        line.Value <- text
        suggestions.Value <- None

    let execute (text: string) =
        write text
        executedLine.Value <- text

    let cycle (step: int) (current: Suggestions) =
        let next = select step current
        line.Value <- selectedLine next
        suggestions.Value <- Some next

    let completeWord (event: Web.KeyboardEvent) =
        match complete cli line.Value with
        // The browser moves the focus.
        | [] -> ()
        | words ->
            event.preventDefault ()
            write (completeLine line.Value words)

            if words.Length > 1 then
                suggestions.Value <-
                    Some
                        {
                            Line = line.Value
                            Words = words
                            Selected = None
                        }

    let onKeyDown (event: Web.KeyboardEvent) =
        match event.key, suggestions.Value with
        | "Tab", Some current ->
            event.preventDefault ()

            cycle
                (if event.shiftKey then
                     -1
                 else
                     1)
                current
        | "Tab", None when not event.shiftKey && line.Value <> "" -> completeWord event
        | "Enter",
          Some {
                   Selected = Some _
               } -> write (finishWord line.Value)
        | "Enter", _ -> execute line.Value
        | "Escape", Some current -> write current.Line
        | _ -> ()

    Html.div
        [
            Html.div
                [
                    attr.id "examples"
                    for example in examples do
                        Html.button
                            [
                                on.click (fun _ ->
                                    execute example
                                    input.Value |> Option.iter (fun element -> element.focus ())
                                )
                                Html.text (
                                    if example = "" then
                                        cli.Name
                                    else
                                        example
                                )
                            ]
                ]
            Html.label
                [
                    attr.id "prompt"
                    Html.span
                        [
                            attr.id "name"
                            Html.text ("$ " + cli.Name)
                        ]
                    Html.input
                        [
                            attr.id "line"
                            attr.aria ("label", "Command line")
                            attr.aria ("describedby", "keys")
                            attr.custom ("autocomplete", "off")
                            attr.custom ("autocapitalize", "off")
                            attr.spellcheck false
                            attr.ref (fun element -> input.Value <- Some element)
                            attr.value line
                            on.input (fun (text: string) -> write text)
                            on.keyDown onKeyDown
                        ]
                ]
            Html.div
                [
                    attr.id "keys"
                    for key, effect in keyHelp do
                        Html.span
                            [
                                Html.elem "kbd" [ Html.text key ]
                                Html.text (" " + effect)
                            ]
                ]
            Html.div
                [
                    attr.id "candidates"
                    Html.switch suggestions suggestionList
                ]
            Html.pre
                [
                    attr.id "output"
                    attr.aria ("live", "polite")
                    attr.onMount (fun element ->
                        let measure () = width.Value <- columns element
                        measure ()

                        window.addEventListener (
                            Web.WindowEventMap.Keys.resize,
                            fun _ -> measure ()
                        )
                    )
                    Html.switch output (fun text -> Html.span (markedText text))
                ]
        ]

/// Copies the light or dark theme of the page to the frame of the example.
let private followTheme () : unit =
    let page = window.parent.document.documentElement

    let copy () =
        page.getAttribute "data-theme"
        |> Option.iter (fun theme -> document.documentElement.setAttribute ("data-theme", theme))

    copy ()

    let options =
        jsOptions<Web.MutationObserverInit> (fun options -> options.attributes <- Some true)

    MutationObserver.Create(fun _ _ -> copy ()).observe (page, options)

/// The inline functions call it with the types.
let mount
    (types: ResultTypes)
    (environment: (string * string) list)
    (examples: string list)
    (cli: Cli<'Globals, 'Command>)
    : unit
    =
    followTheme ()

    Html.mount "terminal" (view types (Map.ofList environment) examples cli)
    |> ignore

/// <summary>
/// Shows a terminal that runs the CLI with environment variables.
/// </summary>
/// <param name="environment">The names and the values of the environment variables.</param>
/// <param name="examples">The command lines that the reader can click, without the program name.</param>
/// <param name="cli">The CLI.</param>
let inline showWithEnvironment
    (environment: (string * string) list)
    (examples: string list)
    (cli: Cli<'Globals, 'Command>)
    : unit
    =
    mount
        {
            Globals = typeof<'Globals>
            Command = typeof<'Command>
        }
        environment
        examples
        cli

/// <summary>
/// Shows a terminal that runs the CLI.
/// </summary>
/// <param name="examples">The command lines that the reader can click, without the program name.</param>
/// <param name="cli">The CLI.</param>
let inline show (examples: string list) (cli: Cli<'Globals, 'Command>) : unit =
    showWithEnvironment [] examples cli
