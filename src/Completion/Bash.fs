module internal EasyBuild.Cli.Shells.Bash

open System
open EasyBuild.Cli

/// The start of a bash command line.
type private BashLine =
    {
        /// The words before the last one, without their quotes.
        Words: string list
        /// The last word, without its quotes.
        Last: string
        /// The position of the last word.
        LastIndex: int
        /// The quote that is still open at the end.
        Quote: char option
    }

let private read (line: string) : BashLine =
    let rec loop
        (index: int)
        (words: string list)
        (last: string)
        (lastIndex: int)
        (quote: char option)
        =
        let next () =
            if index + 1 < line.Length then
                string line.[index + 1]
            else
                ""

        if index >= line.Length then
            {
                Words = List.rev words
                Last = last
                LastIndex = lastIndex
                Quote = quote
            }
        else
            match quote, line.[index] with
            | Some opened, character when character = opened ->
                loop (index + 1) words last lastIndex None
            | None, ('"' | '\'' as character) ->
                loop (index + 1) words last lastIndex (Some character)
            | None, '\\' -> loop (index + 2) words (last + next ()) lastIndex quote
            | Some '"', '\\' when next () <> "" && "\\\"$`".Contains(next ()) ->
                loop (index + 2) words (last + next ()) lastIndex quote
            | None, (' ' | '\t' | '\n') ->
                // Two quotes are an empty word.
                let words =
                    if index = lastIndex then
                        words
                    else
                        last :: words

                loop (index + 1) words "" (index + 1) None
            | _, character -> loop (index + 1) words (last + string character) lastIndex quote

    loop 0 [] "" 0 None

let private isPlain (character: char) =
    Char.IsLetterOrDigit character
    || "_./,:=@%+-".Contains(string character)
    || character > '\u007f'

// Without the escapes, a candidate such as $(command) runs when the user presses Enter.
let private escape (quote: char option) (text: string) : string =
    text
    |> String.collect (fun character ->
        match quote, character with
        | Some '"', ('\\' | '$' | '`' | '"') -> "\\" + string character
        | Some '\'', '\'' -> "'\\''"
        | None, character when not (isPlain character) -> "\\" + string character
        | _ -> string character
    )

/// The script sends the line before the cursor, and the end of it that bash replaces: in <c>--define A:b</c>, only <c>b</c>. With <c>:filenames</c> after them, readline quotes the candidates.
let private answer (complete: string list -> CompletionResult) (words: string list) : string =
    let line, replaced, readlineQuotes =
        match words with
        | [ line; replaced ] -> line, replaced, false
        | [ line; replaced; ":filenames" ] -> line, replaced, true
        | _ -> "", "", false

    let typed = read line

    let kept =
        line.Substring(typed.LastIndex, max 0 (line.Length - typed.LastIndex - replaced.Length))
        |> read

    ShellDriver.answer
        complete
        (List.skip (min 1 typed.Words.Length) typed.Words @ [ typed.Last ])
        kept.Last
        (fun directive candidate ->
            let text = ShellDriver.without kept.Last candidate.Label

            match directive with
            | CompletionDirective.NoFiles when not readlineQuotes -> Some(escape kept.Quote text)
            // bash escapes the text itself when it completes paths.
            | _ -> Some text
        )

let private script =
    """__FUNCTION__() {
__GUARD__    local IFS= directive path prefix kept line reply mode action=-f
    # bash 3 has no compopt, so the script registers the completion with -o filenames.
    [[ "$(type -t compopt)" == builtin ]] || mode=:filenames
    COMPREPLY=()
    {
        read -r directive
        read -r path
        read -r prefix
        read -r kept
        while read -r line; do COMPREPLY+=("$line"); done
    } < <(__COMMAND__ __complete :bash "${COMP_LINE:0:COMP_POINT}" "$2" ${mode:+"$mode"} 2>/dev/null | command tr -d '\r')
    if [[ "$directive" == :[!n]* ]]; then
        if [[ "$directive" == ":directories" ]]; then action=-d; fi
        compopt -o filenames 2>/dev/null
        while read -r line; do
            reply="$prefix$line"
            reply="${reply#"$kept"}"
            # bash adds the / only when the reply is the path.
            if [[ -d "$line" && "$reply" != "$line" ]]; then reply="$reply/"; fi
            COMPREPLY+=("$reply")
        done < <(compgen "$action" -- "$path")
    fi
    if [[ ${#COMPREPLY[@]} -eq 1 && "${COMPREPLY[0]}" == *[/=:@,] ]]; then compopt -o nospace 2>/dev/null; fi
    return 0
}
if [[ "$(type -t compopt)" == builtin ]]; then
    complete -F __FUNCTION__ __COMMAND__
else
    complete -o filenames -F __FUNCTION__ __COMMAND__
fi
"""

let driver: ShellDriver =
    {
        Script = script
        Guard =
            "    command grep -qF '"
            + ShellDriver.marker
            + "' __COMMAND__ 2>/dev/null || { compopt -o default 2>/dev/null; return 0; }\n"
        Answer = answer
    }
