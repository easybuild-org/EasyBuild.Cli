
import { Record, Union } from "fable-library-js/Types.js";
import { ItemModule_options, Token, Token_$reflection } from "./Advanced.js";
import { record_type, bool_type, string_type, list_type, option_type, union_type } from "fable-library-js/Reflection.js";
import { curry2, Lazy, Exception, comparePrimitives, physicalHash } from "fable-library-js/Util.js";
import { Command_matches, Command$1_$reflection } from "./Command.js";
import { Args$1_$reflection } from "./Args.js";
import { singleton, tail, forAll, empty, head, cons, exists, sortBy, append, ofArray, collect, tryFind, isEmpty, reverse, mapIndexed } from "fable-library-js/List.js";
import { Source } from "./Types.js";
import { BuiltInOption, BuiltIn_optionName, BuiltIn_allowsVersion, BuiltIn_isHelpAmong, BuiltIn_tryRootCommand } from "./BuiltIn.js";
import { FSharpChoice$2 } from "fable-library-js/Choice.js";
import { toArray } from "fable-library-js/Option.js";
import { ShapeModule_step } from "./Shape.js";
import { isOption } from "./Tokenizer.js";

export class GroupStop extends Union {
    constructor(tag, fields) {
        super();
        this.tag = tag;
        this.fields = fields;
    }
    cases() {
        return ["End", "Help", "DoubleDash", "Unknown"];
    }
    static End = new GroupStop(0, []);
}

export function GroupStop_$reflection() {
    return union_type("EasyBuild.Cli.GroupStop", [], GroupStop, () => [[], [["Item", Token_$reflection()]], [["Item", Token_$reflection()]], [["Item", Token_$reflection()]]]);
}

export class Target$1 extends Union {
    constructor(tag, fields) {
        super();
        this.tag = tag;
        this.fields = fields;
    }
    cases() {
        return ["Leaf", "Group", "CompletionCommand", "HelpCommand", "Version"];
    }
    static CompletionCommand = new Target$1(2, []);
    static HelpCommand = new Target$1(3, []);
    static Version = new Target$1(4, []);
    Equals(other) {
        return this === other;
    }
    GetHashCode() {
        return physicalHash(this);
    }
}

export function Target$1_$reflection(gen0) {
    return union_type("EasyBuild.Cli.Target`1", [gen0], Target$1, () => [[["command", option_type(Command$1_$reflection(gen0))], ["args", Args$1_$reflection(gen0)]], [["commands", list_type(Command$1_$reflection(gen0))], ["stop", GroupStop_$reflection()]], [], [], []]);
}

/**
 * Parsing step 1 of 3. See <c>Tokenizer</c>.
 */
export class Resolution$1 extends Record {
    constructor(Path, Commands, Target, Pending, Rest, NamesCommand) {
        super();
        this.Path = Path;
        this.Commands = Commands;
        this.Target = Target;
        this.Pending = Pending;
        this.Rest = Rest;
        this.NamesCommand = NamesCommand;
    }
    Equals(other) {
        return this === other;
    }
    GetHashCode() {
        return physicalHash(this);
    }
}

export function Resolution$1_$reflection(gen0) {
    return record_type("EasyBuild.Cli.Resolution`1", [gen0], Resolution$1, () => [["Path", list_type(string_type)], ["Commands", list_type(Command$1_$reflection(gen0))], ["Target", Target$1_$reflection(gen0)], ["Pending", list_type(Token_$reflection())], ["Rest", list_type(Token_$reflection())], ["NamesCommand", bool_type]]);
}

export function Resolve_tokens(arguments$) {
    return mapIndexed((index, text) => (new Token(text, new Source(/* CommandLine */ 0, [index]), new Source(/* CommandLine */ 0, [index]))), arguments$);
}

function Resolve_target(command) {
    if (command.tag === 1) {
        return Target$1.CompletionCommand;
    }
    else {
        return Target$1.HelpCommand;
    }
}

export function Resolve_resolve(globalOptions, hasVersion, hasHelpCommand, followDefaultAtEnd, root, tokens) {
    const $007CRootCommand$007C_$007C = (token) => BuiltIn_tryRootCommand(hasHelpCommand, token.Text);
    const finish = (namesCommand, path, chain, reversedPending, target, rest) => (new Resolution$1(path, chain, target, reverse(reversedPending), rest, namesCommand));
    const group = (namesCommand_1) => ((path_1) => ((chain_1) => ((commands) => ((reversedPending_1) => ((tokens_1) => {
        const isRoot = isEmpty(path_1);
        const defaultCommand = tryFind((_arg) => _arg.IsDefault, commands);
        const final = (reversedPending_2, target_1, rest_1) => (new FSharpChoice$2(/* Choice2Of2 */ 1, [finish(namesCommand_1, path_1, chain_1, reversedPending_2, target_1, rest_1)]));
        const stop = (reversedPending_3, reason, rest_2) => final(reversedPending_3, new Target$1(/* Group */ 1, [commands, reason]), rest_2);
        const optionsOf = (commands_1) => collect((command) => {
            const matchValue = command.Node;
            if (matchValue.tag === 1) {
                return optionsOf(matchValue.fields[0]);
            }
            else {
                return ItemModule_options(matchValue.fields[0].Items);
            }
        }, commands_1);
        const defaultOptions = optionsOf(ofArray(toArray(defaultCommand)));
        const options = append(globalOptions, sortBy((metadata) => {
            if (metadata.Placeholder == null) {
                return true;
            }
            else {
                return metadata.ImplicitValue != null;
            }
        }, optionsOf(commands), {
            Compare: (x, y) => (comparePrimitives(x, y) | 0),
        }));
        const isAmong = (options_1, metadata_1) => exists((other) => (other.Long === metadata_1.Long), options_1);
        const isCommandName = (token_1) => exists((command_1) => Command_matches(token_1.Text, command_1), commands);
        const $007COptionStep$007C_$007C = (tokens_2) => {
            const matchValue_1 = ShapeModule_step(options, (metadata_2, value) => {
                let matchResult;
                if (isAmong(globalOptions, metadata_2)) {
                    matchResult = 0;
                }
                else if ($007CRootCommand$007C_$007C(value) != null) {
                    if (isRoot) {
                        matchResult = 1;
                    }
                    else {
                        matchResult = 2;
                    }
                }
                else {
                    matchResult = 2;
                }
                switch (matchResult) {
                    case 0:
                        return true;
                    case 1:
                        return false;
                    default:
                        return !(isCommandName(value) ? true : isOption(value.Text));
                }
            }, tokens_2);
            let matchResult_1, option_1, step;
            if (matchValue_1 != null) {
                if (matchValue_1.Shape.tag === 2) {
                    matchResult_1 = 0;
                    option_1 = matchValue_1.Shape.fields[0];
                    step = matchValue_1;
                }
                else {
                    matchResult_1 = 1;
                }
            }
            else {
                matchResult_1 = 1;
            }
            switch (matchResult_1) {
                case 0:
                    return [option_1, cons(step.Token, ofArray(toArray(step.Value))), step.Rest];
                default:
                    return undefined;
            }
        };
        const namesCommandAhead = (tokens_3_mut) => {
            namesCommandAhead:
            while (true) {
                const tokens_3 = tokens_3_mut;
                let metadata_3;
                let matchResult_2, option_2, rest_3;
                if (!isEmpty(tokens_3)) {
                    const activePatternResult_1 = $007COptionStep$007C_$007C(tokens_3);
                    if (activePatternResult_1 != null) {
                        matchResult_2 = 1;
                        option_2 = activePatternResult_1[0];
                        rest_3 = activePatternResult_1[2];
                    }
                    else if ($007CRootCommand$007C_$007C(head(tokens_3)) != null) {
                        if (isRoot) {
                            matchResult_2 = 2;
                        }
                        else {
                            matchResult_2 = 3;
                        }
                    }
                    else {
                        matchResult_2 = 3;
                    }
                }
                else {
                    matchResult_2 = 0;
                }
                switch (matchResult_2) {
                    case 0:
                        return false;
                    case 1: {
                        const matchValue_2 = option_2.Rest;
                        let matchResult_3, metadata_4;
                        if (matchValue_2 != null) {
                            if ((metadata_3 = matchValue_2, isAmong(globalOptions, metadata_3) ? true : exists((other_1) => (other_1 === metadata_3), defaultOptions))) {
                                matchResult_3 = 0;
                                metadata_4 = matchValue_2;
                            }
                            else {
                                matchResult_3 = 1;
                            }
                        }
                        else {
                            matchResult_3 = 1;
                        }
                        switch (matchResult_3) {
                            case 0:
                                return false;
                            default: {
                                tokens_3_mut = rest_3;
                                continue namesCommandAhead;
                            }
                        }
                    }
                    case 2:
                        return true;
                    default:
                        if (!isEmpty(tokens_3)) {
                            return isCommandName(head(tokens_3));
                        }
                        else {
                            throw new Exception("Match failure");
                        }
                }
                break;
            }
        };
        const commandAhead = new Lazy(() => namesCommandAhead(tokens_1));
        const orDefault = (reversedPending_4, tokens_4, otherwise) => {
            if (defaultCommand == null) {
                return otherwise();
            }
            else {
                return new FSharpChoice$2(/* Choice1Of2 */ 0, [[defaultCommand, false, reversedPending_4, tokens_4]]);
            }
        };
        const scan = (reversedPending_5_mut, tokens_5_mut) => {
            scan:
            while (true) {
                const reversedPending_5 = reversedPending_5_mut, tokens_5 = tokens_5_mut;
                let matchResult_4, rest_8, token_6, rest_9, token_7, rest_10, token_8, option_3, rest_11, taken, command_7, rest_12;
                if (!isEmpty(tokens_5)) {
                    if (BuiltIn_isHelpAmong(globalOptions, head(tokens_5).Text)) {
                        matchResult_4 = 2;
                        rest_8 = tail(tokens_5);
                        token_6 = head(tokens_5);
                    }
                    else if (BuiltIn_allowsVersion(hasVersion, namesCommand_1) && (head(tokens_5).Text === BuiltIn_optionName(BuiltInOption.Version))) {
                        matchResult_4 = 3;
                        rest_9 = tail(tokens_5);
                        token_7 = head(tokens_5);
                    }
                    else if (head(tokens_5).Text === "--") {
                        matchResult_4 = 4;
                        rest_10 = tail(tokens_5);
                        token_8 = head(tokens_5);
                    }
                    else {
                        const activePatternResult_3 = $007COptionStep$007C_$007C(tokens_5);
                        if (activePatternResult_3 != null) {
                            matchResult_4 = 5;
                            option_3 = activePatternResult_3[0];
                            rest_11 = activePatternResult_3[2];
                            taken = activePatternResult_3[1];
                        }
                        else {
                            const activePatternResult_4 = $007CRootCommand$007C_$007C(head(tokens_5));
                            if (activePatternResult_4 != null) {
                                if (isRoot) {
                                    matchResult_4 = 6;
                                    command_7 = activePatternResult_4;
                                    rest_12 = tail(tokens_5);
                                }
                                else {
                                    matchResult_4 = 7;
                                }
                            }
                            else {
                                matchResult_4 = 7;
                            }
                        }
                    }
                }
                else if (followDefaultAtEnd) {
                    matchResult_4 = 0;
                }
                else {
                    matchResult_4 = 1;
                }
                switch (matchResult_4) {
                    case 0:
                        return orDefault(reversedPending_5, empty(), () => stop(reversedPending_5, GroupStop.End, empty()));
                    case 1:
                        return stop(reversedPending_5, GroupStop.End, empty());
                    case 2:
                        return stop(reversedPending_5, new GroupStop(/* Help */ 1, [token_6]), rest_8);
                    case 3:
                        return final(reversedPending_5, Target$1.Version, rest_9);
                    case 4:
                        return orDefault(reversedPending_5, tokens_5, () => stop(reversedPending_5, new GroupStop(/* DoubleDash */ 2, [token_8]), rest_10));
                    case 5: {
                        const pending = append(reverse(taken), reversedPending_5);
                        const matchValue_3 = option_3.Rest;
                        let matchResult_5, metadata_6, command_6;
                        if (matchValue_3 != null) {
                            if (isAmong(globalOptions, matchValue_3)) {
                                matchResult_5 = 0;
                                metadata_6 = matchValue_3;
                            }
                            else if (isEmpty(option_3.Unknown) && forAll(curry2(isAmong)(globalOptions), option_3.Known)) {
                                matchResult_5 = 1;
                            }
                            else if (defaultCommand != null) {
                                if (!commandAhead.Value) {
                                    matchResult_5 = 2;
                                    command_6 = defaultCommand;
                                }
                                else {
                                    matchResult_5 = 3;
                                }
                            }
                            else {
                                matchResult_5 = 3;
                            }
                        }
                        else if (isEmpty(option_3.Unknown) && forAll(curry2(isAmong)(globalOptions), option_3.Known)) {
                            matchResult_5 = 1;
                        }
                        else if (defaultCommand != null) {
                            if (!commandAhead.Value) {
                                matchResult_5 = 2;
                                command_6 = defaultCommand;
                            }
                            else {
                                matchResult_5 = 3;
                            }
                        }
                        else {
                            matchResult_5 = 3;
                        }
                        switch (matchResult_5) {
                            case 0: {
                                reversedPending_5_mut = append(reverse(rest_11), pending);
                                tokens_5_mut = empty();
                                continue scan;
                            }
                            case 1: {
                                reversedPending_5_mut = pending;
                                tokens_5_mut = rest_11;
                                continue scan;
                            }
                            case 2:
                                return new FSharpChoice$2(/* Choice1Of2 */ 0, [[command_6, false, reversedPending_5, tokens_5]]);
                            default: {
                                reversedPending_5_mut = pending;
                                tokens_5_mut = rest_11;
                                continue scan;
                            }
                        }
                    }
                    case 6:
                        return final(reversedPending_5, Resolve_target(command_7), rest_12);
                    default:
                        if (!isEmpty(tokens_5)) {
                            const token_9 = head(tokens_5);
                            const rest_13 = tail(tokens_5);
                            const matchValue_5 = tryFind((command_8) => Command_matches(token_9.Text, command_8), commands);
                            if (matchValue_5 == null) {
                                return orDefault(reversedPending_5, tokens_5, () => stop(reversedPending_5, new GroupStop(/* Unknown */ 3, [token_9]), rest_13));
                            }
                            else {
                                return new FSharpChoice$2(/* Choice1Of2 */ 0, [[matchValue_5, true, reversedPending_5, rest_13]]);
                            }
                        }
                        else {
                            throw new Exception("Match failure");
                        }
                }
                break;
            }
        };
        const matchValue_6 = scan(reversedPending_1, tokens_1);
        return (matchValue_6.tag === 1) ? matchValue_6.fields[0] : enter(namesCommand_1 ? true : matchValue_6.fields[0][1])(path_1)(chain_1)(matchValue_6.fields[0][0])(matchValue_6.fields[0][2])(matchValue_6.fields[0][3]);
    })))));
    const enter = (namesCommand_2) => ((path_2) => ((chain_2) => ((command_11) => ((reversedPending_7) => ((rest_15) => {
        const path_3 = append(path_2, singleton(command_11.Name));
        const chain_3 = append(chain_2, singleton(command_11));
        const matchValue_7 = command_11.Node;
        return (matchValue_7.tag === 0) ? finish(namesCommand_2, path_3, chain_3, reversedPending_7, new Target$1(/* Leaf */ 0, [command_11, matchValue_7.fields[0]]), rest_15) : group(namesCommand_2)(path_3)(chain_3)(matchValue_7.fields[0])(reversedPending_7)(rest_15);
    })))));
    let matchResult_6, command_12, rest_16, args_2, commands_2;
    if (root.tag === 1) {
        matchResult_6 = 2;
        commands_2 = root.fields[0];
    }
    else if (!isEmpty(tokens)) {
        const activePatternResult_5 = $007CRootCommand$007C_$007C(head(tokens));
        if (activePatternResult_5 != null) {
            matchResult_6 = 0;
            command_12 = activePatternResult_5;
            rest_16 = tail(tokens);
        }
        else {
            matchResult_6 = 1;
            args_2 = root.fields[0];
        }
    }
    else {
        matchResult_6 = 1;
        args_2 = root.fields[0];
    }
    switch (matchResult_6) {
        case 0:
            return finish(false, empty(), empty(), empty(), Resolve_target(command_12), rest_16);
        case 1:
            return finish(false, empty(), empty(), empty(), new Target$1(/* Leaf */ 0, [undefined, args_2]), tokens);
        default:
            return group(false)(empty())(empty())(commands_2)(empty())(tokens);
    }
}

/**
 * The default command. When it is a group, the default command of that group.
 */
export function Resolve_defaultLeaf(commands_mut) {
    Resolve_defaultLeaf:
    while (true) {
        const commands = commands_mut;
        const option_1 = tryFind((_arg) => _arg.IsDefault, commands);
        if (option_1 != null) {
            const command = option_1;
            const matchValue = command.Node;
            if (matchValue.tag === 1) {
                commands_mut = matchValue.fields[0];
                continue Resolve_defaultLeaf;
            }
            else {
                return [command, matchValue.fields[0]];
            }
        }
        else {
            return undefined;
        }
        break;
    }
}

/**
 * Follows command names only. The tokens in the result are those that name no command.
 */
export function Resolve_helpTopic(path_mut, node_mut, tokens_mut) {
    Resolve_helpTopic:
    while (true) {
        const path = path_mut, node = node_mut, tokens = tokens_mut;
        let matchResult, commands, rest, token;
        if (node.tag === 1) {
            if (!isEmpty(tokens)) {
                matchResult = 0;
                commands = node.fields[0];
                rest = tail(tokens);
                token = head(tokens);
            }
            else {
                matchResult = 1;
            }
        }
        else {
            matchResult = 1;
        }
        switch (matchResult) {
            case 0: {
                const matchValue_1 = tryFind((command) => Command_matches(token.Text, command), commands);
                if (matchValue_1 == null) {
                    return [path, node, tokens];
                }
                else {
                    const command_1 = matchValue_1;
                    path_mut = append(path, singleton(command_1.Name));
                    node_mut = command_1.Node;
                    tokens_mut = rest;
                    continue Resolve_helpTopic;
                }
            }
            default:
                return [path, node, tokens];
        }
        break;
    }
}

export function Resolve_commandPath(resolution) {
    if (resolution.Target.tag === 2) {
        return singleton("completion");
    }
    else {
        return resolution.Path;
    }
}

