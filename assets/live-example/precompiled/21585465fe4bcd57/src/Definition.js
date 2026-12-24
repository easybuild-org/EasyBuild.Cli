
import { physicalHash } from "fable-library-js/Util.js";
import { Union, Record } from "fable-library-js/Types.js";
import { char_type, list_type, union_type, record_type, bool_type, lambda_type, option_type, string_type } from "fable-library-js/Reflection.js";
import { Args$1_$reflection } from "./Args.js";
import { Node$1_$reflection } from "./Command.js";
import { cons, map, ofArray } from "fable-library-js/List.js";
import { isNullOrEmpty, isNullOrWhiteSpace, join } from "fable-library-js/String.js";
import { ArgsBuilderModule_args, ArgsBuilder__Source_FD6C9ED, ArgsBuilder__MergeSources_566CE60, ArgsBuilder__BindReturn_76FB0A5B } from "./Builder.js";
import { CliOption_create, CliOption_withHelp, CliOption_optional, Argument_create, Argument_withHelp, Argument_required } from "./Options.js";
import { Value_string, Value_validate, Value_withPlaceholder, Value_choice } from "./Value.js";
import { exists } from "fable-library-js/Seq.js";
import { isWhiteSpace } from "fable-library-js/Char.js";
import { FSharpResult$2 } from "fable-library-js/Result.js";

/**
 * The definition of a CLI.
 * 
 * <c>'Globals</c> is the value of the global options. <c>'Command</c> is the value of the command that the user runs.
 */
export class Cli$2 extends Record {
    constructor(Name, Version, Description, Globals, Root, Configuration, HelpCommand) {
        super();
        this.Name = Name;
        this.Version = Version;
        this.Description = Description;
        this.Globals = Globals;
        this.Root = Root;
        this.Configuration = Configuration;
        this.HelpCommand = HelpCommand;
    }
    Equals(other) {
        return this === other;
    }
    GetHashCode() {
        return physicalHash(this);
    }
}

export function Cli$2_$reflection(gen0, gen1) {
    return record_type("EasyBuild.Cli.Cli`2", [gen0, gen1], Cli$2, () => [["Name", string_type], ["Version", option_type(string_type)], ["Description", string_type], ["Globals", Args$1_$reflection(gen0)], ["Root", Node$1_$reflection(gen1)], ["Configuration", lambda_type(string_type, option_type(string_type))], ["HelpCommand", bool_type]]);
}

/**
 * The quantity of help text.
 */
export class HelpDetail extends Union {
    constructor(tag, fields) {
        super();
        this.tag = tag;
        this.fields = fields;
    }
    cases() {
        return ["Short", "Long"];
    }
    static Short = new HelpDetail(0, []);
    static Long = new HelpDetail(1, []);
}

export function HelpDetail_$reflection() {
    return union_type("EasyBuild.Cli.HelpDetail", [], HelpDetail, () => [[], []]);
}

/**
 * A shell that the library generates completion scripts for.
 */
export class Shell extends Union {
    constructor(tag, fields) {
        super();
        this.tag = tag;
        this.fields = fields;
    }
    cases() {
        return ["Bash", "Zsh", "Fish", "PowerShell"];
    }
    static Bash = new Shell(0, []);
    static Zsh = new Shell(1, []);
    static Fish = new Shell(2, []);
    static PowerShell = new Shell(3, []);
}

export function Shell_$reflection() {
    return union_type("EasyBuild.Cli.Shell", [], Shell, () => [[], [], [], []]);
}

export const ShellModule_all = ofArray([Shell.Bash, Shell.Zsh, Shell.Fish, Shell.PowerShell]);

/**
 * Gives the command-line name of a shell (<c>bash</c>, <c>zsh</c>, <c>fish</c>, or <c>pwsh</c>).
 */
export function ShellModule_name(shell) {
    switch (shell.tag) {
        case 1:
            return "zsh";
        case 2:
            return "fish";
        case 3:
            return "pwsh";
        default:
            return "bash";
    }
}

/**
 * What the command line asks for.
 */
export class CliResult$2 extends Union {
    constructor(tag, fields) {
        super();
        this.tag = tag;
        this.fields = fields;
    }
    cases() {
        return ["Parsed", "ShowHelp", "ShowVersion", "ShowCompletionScript", "Complete"];
    }
}

export function CliResult$2_$reflection(gen0, gen1) {
    return union_type("EasyBuild.Cli.CliResult`2", [gen0, gen1], CliResult$2, () => [[["globals", gen0], ["command", gen1], ["warnings", list_type(string_type)]], [["path", list_type(string_type)], ["detail", HelpDetail_$reflection()]], [["version", string_type]], [["shell", Shell_$reflection()], ["commandName", string_type]], [["words", list_type(string_type)]]]);
}

/**
 * The kinds of mistakes in the definition of a CLI.
 */
export class CliProblemKind extends Union {
    constructor(tag, fields) {
        super();
        this.tag = tag;
        this.fields = fields;
    }
    cases() {
        return ["DuplicateOption", "DuplicateShortOption", "ReservedOption", "InvalidOptionName", "RequiredAfterOptional", "NotLast", "GlobalArgument", "DuplicateArgument", "InvalidArgumentName", "UnreachableOption", "UnnegatableDefaultTrue", "InvalidCliName", "InvalidCommandName", "DuplicateCommand", "ReservedCommand", "EmptyGroup", "MultipleDefaultCommands", "InvalidValue"];
    }
    static EmptyGroup = new CliProblemKind(15, []);
}

export function CliProblemKind_$reflection() {
    return union_type("EasyBuild.Cli.CliProblemKind", [], CliProblemKind, () => [[["name", string_type]], [["short", char_type]], [["name", string_type]], [["name", string_type]], [["name", string_type]], [["name", string_type]], [["name", string_type]], [["name", string_type]], [["name", string_type]], [["name", string_type], ["negatable", string_type]], [["name", string_type]], [["name", string_type]], [["name", string_type]], [["name", string_type]], [["name", string_type]], [], [["names", list_type(string_type)]], [["name", string_type], ["reason", string_type]]]);
}

/**
 * A mistake in the definition of a CLI.
 */
export class CliProblem extends Record {
    constructor(Path, Kind) {
        super();
        this.Path = Path;
        this.Kind = Kind;
    }
}

export function CliProblem_$reflection() {
    return record_type("EasyBuild.Cli.CliProblem", [], CliProblem, () => [["Path", list_type(string_type)], ["Kind", CliProblemKind_$reflection()]]);
}

/**
 * Gives the English message of a problem, after the CLI name and the command path. A blank CLI name is left out.
 */
export function CliProblemModule_message(cliName, problem) {
    let text;
    const matchValue = problem.Kind;
    text = ((matchValue.tag === 1) ? (("short option -" + matchValue.fields[0]) + " is defined more than once") : ((matchValue.tag === 2) ? (`option ${matchValue.fields[0] || ""} is reserved by the CLI`) : ((matchValue.tag === 3) ? (`option name '${matchValue.fields[0] || ""}' is invalid, a long name starts with -- and contains no space or =, and a short name is not -`) : ((matchValue.tag === 4) ? (`required argument ${matchValue.fields[0] || ""} comes after an optional one`) : ((matchValue.tag === 5) ? (`${matchValue.fields[0] || ""} takes the remaining values, so it must be the last argument`) : ((matchValue.tag === 6) ? (`global options cannot have the positional argument ${matchValue.fields[0] || ""}`) : ((matchValue.tag === 7) ? (`argument ${matchValue.fields[0] || ""} is defined more than once`) : ((matchValue.tag === 8) ? (`argument name '${matchValue.fields[0] || ""}' is invalid, a name is not blank`) : ((matchValue.tag === 9) ? (`option ${matchValue.fields[0] || ""} hides the negation of ${matchValue.fields[1] || ""}`) : ((matchValue.tag === 10) ? (`flag ${matchValue.fields[0] || ""} defaults to true without Flag.withNegation, so the user cannot turn it off`) : ((matchValue.tag === 11) ? (`program name '${matchValue.fields[0] || ""}' is invalid, a name is not blank`) : ((matchValue.tag === 12) ? (`command name '${matchValue.fields[0] || ""}' is invalid, a name is not blank, does not start with - and contains no space`) : ((matchValue.tag === 13) ? (`command name or alias '${matchValue.fields[0] || ""}' is used more than once`) : ((matchValue.tag === 14) ? (`command name '${matchValue.fields[0] || ""}' is reserved by the CLI`) : ((matchValue.tag === 15) ? "the group has no commands" : ((matchValue.tag === 16) ? (`only one command can be the default, but ${join(", ", map((name_14) => (`'${name_14 || ""}'`), matchValue.fields[0])) || ""} are`) : ((matchValue.tag === 17) ? (`${matchValue.fields[0] || ""}: ${matchValue.fields[1] || ""}`) : (`option ${matchValue.fields[0] || ""} is defined more than once`))))))))))))))))));
    const prefix = isNullOrWhiteSpace(cliName) ? join(" ", problem.Path) : join(" ", cons(cliName, problem.Path));
    if (prefix === "") {
        return text;
    }
    else {
        return (prefix + ": ") + text;
    }
}

export const CompletionCommand_args = ArgsBuilder__BindReturn_76FB0A5B(ArgsBuilderModule_args, ArgsBuilder__MergeSources_566CE60(ArgsBuilderModule_args, ArgsBuilder__Source_FD6C9ED(ArgsBuilderModule_args, Argument_required(Argument_withHelp("Shell to print the completion script for", Argument_create("<SHELL>", Value_choice(map((shell) => [ShellModule_name(shell), shell], ShellModule_all)))))), ArgsBuilder__Source_FD6C9ED(ArgsBuilderModule_args, CliOption_optional(CliOption_withHelp("Register the completion under this command name", CliOption_create("--as", Value_withPlaceholder("<NAME>", Value_validate((name) => {
    if (isNullOrEmpty(name) ? true : exists(isWhiteSpace, name.split(""))) {
        return new FSharpResult$2(/* Error */ 1, [`'${name || ""}' is invalid, a name is not blank and contains no space`]);
    }
    else {
        return new FSharpResult$2(/* Ok */ 0, [name]);
    }
}, Value_string))))))), (_arg) => [_arg[0], _arg[1]]);

