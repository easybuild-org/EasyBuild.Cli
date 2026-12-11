module internal EasyBuild.Cli.Shells.PowerShell

open System
open EasyBuild.Cli

let private isPlain (text: string) =
    not ("@%~".Contains(string text.[0]))
    && text
       |> Seq.forall (fun character ->
           Char.IsLetterOrDigit character || "_./\\:=+@%~-".Contains(string character)
       )

// Without the quotes, a candidate such as $(command) runs when the user presses Enter.
let private quote (text: string) : string =
    let content =
        text
        |> String.collect (fun character ->
            match character with
            // PowerShell reads the typographic quotes as '
            | '\''
            | '\u2018'
            | '\u2019'
            | '\u201a'
            | '\u201b' -> string character + string character
            | _ -> string character
        )

    "'" + content + "'"

/// The script sends <c>new</c> when the user starts a word, or the kind of the last word: <c>list</c> or <c>text</c>. The words follow.
let private answer (complete: string list -> CompletionResult) (words: string list) : string =
    let kind, words =
        match words with
        // Windows drops an empty argument that PowerShell gives to a batch file.
        | "new" :: words -> "new", words @ [ "" ]
        | kind :: words -> kind, words
        | [] -> "", []

    let current = words |> List.tryLast |> Option.defaultValue ""

    // PowerShell replaces only the last element of a list.
    let kept =
        if kind = "list" then
            current.Substring(0, current.LastIndexOf ',' + 1)
        else
            ""

    ShellDriver.answer
        complete
        words
        kept
        (fun _ candidate ->
            let text = ShellDriver.without kept candidate.Label

            let description =
                if String.IsNullOrEmpty candidate.Description then
                    candidate.Label
                else
                    candidate.Description

            let line text =
                Some(text + "\t" + candidate.Label + "\t" + description)

            if isPlain text then
                line text
            // PowerShell splits a list that has quotes.
            elif kept <> "" then
                None
            else
                line (quote text)
        )

let private script =
    """Register-ArgumentCompleter -Native -CommandName '__COMMAND__' -ScriptBlock {
    param($wordToComplete, $commandAst, $cursorPosition)
__GUARD__    # Parse the text before the cursor again, to leave out the words after it.
    $start = $commandAst.Extent.StartOffset
    $typed = $commandAst.Extent.StartScriptPosition.GetFullScript()
    $typed = $typed.Substring($start, [Math]::Min($cursorPosition, $typed.Length) - $start)
    $script = [System.Management.Automation.Language.Parser]::ParseInput($typed, [ref]$null, [ref]$null)
    $command = $script.Find({ param($node) $node -is [System.Management.Automation.Language.CommandAst] }, $true)
    if (-not $command) { return }
    $last = $command.CommandElements[-1]
    $isString = { param($node) $node -is [System.Management.Automation.Language.StringConstantExpressionAst] -or $node -is [System.Management.Automation.Language.ExpandableStringExpressionAst] }
    $words = @($command.CommandElements | Select-Object -Skip 1 | ForEach-Object { if (& $isString $_) { $_.Value } else { $_.Extent.Text } })
    $isNew = $last.Extent.EndOffset -lt $typed.Length -or $words.Length -eq 0
    $kind = if ($isNew) { 'new' } elseif (& $isString $last) { 'text' } else { 'list' }
    $output = @(& '__COMMAND__' __complete :pwsh $kind @words 2>$null)
    if ($output.Length -lt 4) { return }
    $directive, $path, $prefix, $kept = $output[0..3]
    $results = @(
        foreach ($line in @($output | Select-Object -Skip 4)) {
            $text, $label, $description = $line -split "`t", 3
            [System.Management.Automation.CompletionResult]::new($text, $label, 'ParameterValue', $description)
        }
        if ($directive -ne ':nofiles') {
            foreach ($file in [System.Management.Automation.CompletionCompleters]::CompleteFilename($path)) {
                if ($directive -eq ':directories' -and $file.ResultType -ne 'ProviderContainer') { continue }
                $text = $file.CompletionText
                if ($prefix -or $kept) {
                    if ($text.StartsWith("'")) { $text = $text.Substring(1, $text.Length - 2).Replace("''", "'") }
                    $text = $prefix + $text
                    if ($text.StartsWith($kept, [StringComparison]::Ordinal)) { $text = $text.Substring($kept.Length) }
                    if ($text -notmatch '^[\w./\\:=+-][\w./\\:=+@%~-]*$') {
                        # PowerShell splits a list that has quotes.
                        if ($kept) { continue }
                        $text = "'" + [System.Management.Automation.Language.CodeGeneration]::EscapeSingleQuotedStringContent($text) + "'"
                    }
                }
                [System.Management.Automation.CompletionResult]::new($text, $file.ListItemText, $file.ResultType, $file.ToolTip)
            }
        }
    )
    # PowerShell completes files when there is no result.
    if ($results.Length -eq 0) { '' } else { $results }
}
"""

let driver: ShellDriver =
    {
        Script = script
        Guard =
            "    if (-not (Select-String -Quiet -SimpleMatch '"
            + ShellDriver.marker
            + "' -LiteralPath '__COMMAND__' -ErrorAction SilentlyContinue)) { return }\n"
        Answer = answer
    }
