
import { isNullOrEmpty, substring, getCharAtIndex } from "fable-library-js/String.js";
import { collect, forAll } from "fable-library-js/Seq.js";
import { isLetterOrDigit } from "fable-library-js/Char.js";
import { tryLast, singleton, tail, append, head, empty, isEmpty } from "fable-library-js/List.js";
import { defaultArg } from "fable-library-js/Option.js";
import { ShellDriver, ShellDriverModule_without, ShellDriverModule_answer } from "./Shell.js";

function isPlain(text) {
    if (!("@%~".indexOf(text[0] ?? getCharAtIndex(text, 0)) >= 0)) {
        return forAll((character) => {
            if (isLetterOrDigit(character)) {
                return true;
            }
            else {
                return "_./\\:=+@%~-".indexOf(character) >= 0;
            }
        }, text.split(""));
    }
    else {
        return false;
    }
}

function quote(text) {
    return ("\'" + (Array.from(collect((character) => {
        switch (character) {
            case "\'":
            case "‘":
            case "’":
            case "‚":
            case "‛":
                return character + character;
            default:
                return character;
        }
    }, text.split(""))).join(''))) + "\'";
}

function answer(complete, words) {
    const patternInput = isEmpty(words) ? ["", empty()] : ((head(words) === "new") ? ["new", append(tail(words), singleton(""))] : [head(words), tail(words)]);
    const words_3 = patternInput[1];
    const current = defaultArg(tryLast(words_3), "");
    const kept = (patternInput[0] === "list") ? substring(current, 0, (current.lastIndexOf(",") + 1) | 0) : "";
    return ShellDriverModule_answer(complete, words_3, kept, (_arg, candidate) => {
        const text = ShellDriverModule_without(kept, candidate.Label);
        const description = isNullOrEmpty(candidate.Description) ? candidate.Label : candidate.Description;
        const line = (text_1) => ((((text_1 + "\t") + candidate.Label) + "\t") + description);
        return isPlain(text) ? line(text) : ((kept !== "") ? undefined : line(quote(text)));
    });
}

const script = "Register-ArgumentCompleter -Native -CommandName \'__COMMAND__\' -ScriptBlock {\n    param($wordToComplete, $commandAst, $cursorPosition)\n__GUARD__    # Parse the text before the cursor again, to leave out the words after it.\n    $start = $commandAst.Extent.StartOffset\n    $typed = $commandAst.Extent.StartScriptPosition.GetFullScript()\n    $typed = $typed.Substring($start, [Math]::Min($cursorPosition, $typed.Length) - $start)\n    $script = [System.Management.Automation.Language.Parser]::ParseInput($typed, [ref]$null, [ref]$null)\n    $command = $script.Find({ param($node) $node -is [System.Management.Automation.Language.CommandAst] }, $true)\n    if (-not $command) { return }\n    $last = $command.CommandElements[-1]\n    $isString = { param($node) $node -is [System.Management.Automation.Language.StringConstantExpressionAst] -or $node -is [System.Management.Automation.Language.ExpandableStringExpressionAst] }\n    $words = @($command.CommandElements | Select-Object -Skip 1 | ForEach-Object { if (& $isString $_) { $_.Value } else { $_.Extent.Text } })\n    $isNew = $last.Extent.EndOffset -lt $typed.Length -or $words.Length -eq 0\n    $kind = if ($isNew) { \'new\' } elseif (& $isString $last) { \'text\' } else { \'list\' }\n    $output = @(& \'__COMMAND__\' __complete :pwsh $kind @words 2>$null)\n    if ($output.Length -lt 4) { return }\n    $directive, $path, $prefix, $kept = $output[0..3]\n    $results = @(\n        foreach ($line in @($output | Select-Object -Skip 4)) {\n            $text, $label, $description = $line -split \"`t\", 3\n            [System.Management.Automation.CompletionResult]::new($text, $label, \'ParameterValue\', $description)\n        }\n        if ($directive -ne \':nofiles\') {\n            foreach ($file in [System.Management.Automation.CompletionCompleters]::CompleteFilename($path)) {\n                if ($directive -eq \':directories\' -and $file.ResultType -ne \'ProviderContainer\') { continue }\n                $text = $file.CompletionText\n                if ($prefix -or $kept) {\n                    if ($text.StartsWith(\"\'\")) { $text = $text.Substring(1, $text.Length - 2).Replace(\"\'\'\", \"\'\") }\n                    $text = $prefix + $text\n                    if ($text.StartsWith($kept, [StringComparison]::Ordinal)) { $text = $text.Substring($kept.Length) }\n                    if ($text -notmatch \'^[\\w./\\\\:=+-][\\w./\\\\:=+@%~-]*$\') {\n                        # PowerShell splits a list that has quotes.\n                        if ($kept) { continue }\n                        $text = \"\'\" + [System.Management.Automation.Language.CodeGeneration]::EscapeSingleQuotedStringContent($text) + \"\'\"\n                    }\n                }\n                [System.Management.Automation.CompletionResult]::new($text, $file.ListItemText, $file.ResultType, $file.ToolTip)\n            }\n        }\n    )\n    # PowerShell completes files when there is no result.\n    if ($results.Length -eq 0) { \'\' } else { $results }\n}\n";

export const driver = new ShellDriver(script, "    if (-not (Select-String -Quiet -SimpleMatch \'easybuild-cli: completion\' -LiteralPath \'__COMMAND__\' -ErrorAction SilentlyContinue)) { return }\n", answer);

