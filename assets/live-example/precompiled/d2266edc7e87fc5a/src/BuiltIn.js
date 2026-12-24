
import { Union } from "fable-library-js/Types.js";
import { union_type } from "fable-library-js/Reflection.js";
import { empty, singleton, append, delay, toList } from "fable-library-js/Seq.js";
import { tryFind } from "fable-library-js/List.js";
import { startsWith, getCharAtIndex } from "fable-library-js/String.js";
import { OptionMetadataModule_tryFindShort } from "./Advanced.js";

export class BuiltInOption extends Union {
    constructor(tag, fields) {
        super();
        this.tag = tag;
        this.fields = fields;
    }
    cases() {
        return ["Help", "Version"];
    }
    static Help = new BuiltInOption(0, []);
    static Version = new BuiltInOption(1, []);
}

export function BuiltInOption_$reflection() {
    return union_type("EasyBuild.Cli.BuiltInOption", [], BuiltInOption, () => [[], []]);
}

export class BuiltInCommand extends Union {
    constructor(tag, fields) {
        super();
        this.tag = tag;
        this.fields = fields;
    }
    cases() {
        return ["Help", "Completion"];
    }
    static Help = new BuiltInCommand(0, []);
    static Completion = new BuiltInCommand(1, []);
}

export function BuiltInCommand_$reflection() {
    return union_type("EasyBuild.Cli.BuiltInCommand", [], BuiltInCommand, () => [[], []]);
}

export const BuiltIn_shortHelp = "h";

export function BuiltIn_optionName(option) {
    if (option.tag === 1) {
        return "--version";
    }
    else {
        return "--help";
    }
}

export function BuiltIn_commandName(command) {
    if (command.tag === 1) {
        return "completion";
    }
    else {
        return "help";
    }
}

export const BuiltIn_completeCommand = "__complete";

export function BuiltIn_allowsVersion(hasVersion, namesCommand) {
    if (hasVersion) {
        return !namesCommand;
    }
    else {
        return false;
    }
}

export function BuiltIn_options(hasVersion, namesCommand) {
    return toList(delay(() => append(singleton(BuiltInOption.Help), delay(() => (BuiltIn_allowsVersion(hasVersion, namesCommand) ? singleton(BuiltInOption.Version) : empty())))));
}

export function BuiltIn_rootCommands(hasHelpCommand) {
    return toList(delay(() => append(hasHelpCommand ? singleton(BuiltInCommand.Help) : empty(), delay(() => singleton(BuiltInCommand.Completion)))));
}

export function BuiltIn_tryRootCommand(hasHelpCommand, text) {
    return tryFind((command) => (BuiltIn_commandName(command) === text), BuiltIn_rootCommands(hasHelpCommand));
}

export function BuiltIn_isHelp(text) {
    if (text === BuiltIn_optionName(BuiltInOption.Help)) {
        return true;
    }
    else {
        return text === ("-" + BuiltIn_shortHelp);
    }
}

/**
 * True for <c>-h</c>, also bundled with known short options: <c>-vh</c>, <c>-hv</c>, <c>-hp80</c>.
 */
export function BuiltIn_isShortHelp(options, text) {
    const shorts = (index_mut, seenHelp_mut) => {
        shorts:
        while (true) {
            const index = index_mut, seenHelp = seenHelp_mut;
            if (index >= text.length) {
                return seenHelp;
            }
            else if ((text[index] ?? getCharAtIndex(text, index)) === BuiltIn_shortHelp) {
                index_mut = ((index + 1) | 0);
                seenHelp_mut = true;
                continue shorts;
            }
            else {
                const matchValue = OptionMetadataModule_tryFindShort(text[index] ?? getCharAtIndex(text, index), options);
                if (matchValue == null) {
                    return false;
                }
                else if (matchValue.Placeholder == null) {
                    const metadata_1 = matchValue;
                    index_mut = ((index + 1) | 0);
                    seenHelp_mut = seenHelp;
                    continue shorts;
                }
                else {
                    return seenHelp;
                }
            }
            break;
        }
    };
    if ((startsWith(text, "-", 4) && (text.length > 1)) && !startsWith(text, "--", 4)) {
        return shorts(1, false);
    }
    else {
        return false;
    }
}

export function BuiltIn_isHelpAmong(options, text) {
    if (text === BuiltIn_optionName(BuiltInOption.Help)) {
        return true;
    }
    else {
        return BuiltIn_isShortHelp(options, text);
    }
}

