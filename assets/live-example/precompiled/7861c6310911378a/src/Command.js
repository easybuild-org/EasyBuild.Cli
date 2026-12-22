
import { physicalHash } from "fable-library-js/Util.js";
import { Union, Record } from "fable-library-js/Types.js";
import { union_type, record_type, option_type, bool_type, list_type, string_type } from "fable-library-js/Reflection.js";
import { Args_map, Args$1_$reflection } from "./Args.js";
import { exists, singleton, append, map, empty } from "fable-library-js/List.js";

/**
 * A command of the CLI. It has options and arguments, or it contains other commands.
 */
export class Command$1 extends Record {
    constructor(Name, Description, Aliases, Examples, Hidden, Deprecated, IsDefault, StopAtFirstPositional, Node$) {
        super();
        this.Name = Name;
        this.Description = Description;
        this.Aliases = Aliases;
        this.Examples = Examples;
        this.Hidden = Hidden;
        this.Deprecated = Deprecated;
        this.IsDefault = IsDefault;
        this.StopAtFirstPositional = StopAtFirstPositional;
        this.Node = Node$;
    }
    Equals(other) {
        return this === other;
    }
    GetHashCode() {
        return physicalHash(this);
    }
}

export function Command$1_$reflection(gen0) {
    return record_type("EasyBuild.Cli.Command`1", [gen0], Command$1, () => [["Name", string_type], ["Description", string_type], ["Aliases", list_type(string_type)], ["Examples", list_type(string_type)], ["Hidden", bool_type], ["Deprecated", option_type(string_type)], ["IsDefault", bool_type], ["StopAtFirstPositional", bool_type], ["Node", Node$1_$reflection(gen0)]]);
}

/**
 * The content of a command.
 */
export class Node$1 extends Union {
    constructor(tag, fields) {
        super();
        this.tag = tag;
        this.fields = fields;
    }
    cases() {
        return ["Leaf", "Group"];
    }
    Equals(other) {
        return this === other;
    }
    GetHashCode() {
        return physicalHash(this);
    }
}

export function Node$1_$reflection(gen0) {
    return union_type("EasyBuild.Cli.Node`1", [gen0], Node$1, () => [[["Item", Args$1_$reflection(gen0)]], [["Item", list_type(Command$1_$reflection(gen0))]]]);
}

function Command_make(name, node) {
    return new Command$1(name, "", empty(), empty(), false, undefined, false, false, node);
}

/**
 * Creates a command with options and arguments.
 */
export function Command_create(name, args) {
    return Command_make(name, new Node$1(/* Leaf */ 0, [args]));
}

/**
 * Creates a command that contains other commands.
 */
export function Command_group(name, commands) {
    return Command_make(name, new Node$1(/* Group */ 1, [commands]));
}

/**
 * Transforms the value of the command and of all the commands that it contains.
 */
export function Command_map(mapping, command) {
    let matchValue;
    return new Command$1(command.Name, command.Description, command.Aliases, command.Examples, command.Hidden, command.Deprecated, command.IsDefault, command.StopAtFirstPositional, (matchValue = command.Node, (matchValue.tag === 1) ? (new Node$1(/* Group */ 1, [map((command_1) => Command_map(mapping, command_1), matchValue.fields[0])])) : (new Node$1(/* Leaf */ 0, [Args_map(mapping, matchValue.fields[0])]))));
}

/**
 * Sets the description in help. The first paragraph is the short description that <c>-h</c> shows.
 */
export function Command_withHelp(help, command) {
    return new Command$1(command.Name, help, command.Aliases, command.Examples, command.Hidden, command.Deprecated, command.IsDefault, command.StopAtFirstPositional, command.Node);
}

/**
 * Adds a name that the user can type instead of the command name.
 */
export function Command_withAlias(alias, command) {
    return new Command$1(command.Name, command.Description, append(command.Aliases, singleton(alias)), command.Examples, command.Hidden, command.Deprecated, command.IsDefault, command.StopAtFirstPositional, command.Node);
}

/**
 * Adds a command line to the examples of long help.
 */
export function Command_withExample(example, command) {
    return new Command$1(command.Name, command.Description, command.Aliases, append(command.Examples, singleton(example)), command.Hidden, command.Deprecated, command.IsDefault, command.StopAtFirstPositional, command.Node);
}

/**
 * Removes the command from help and completion. The command continues to run.
 */
export function Command_hidden(command) {
    return new Command$1(command.Name, command.Description, command.Aliases, command.Examples, true, command.Deprecated, command.IsDefault, command.StopAtFirstPositional, command.Node);
}

/**
 * Shows a warning with <c>message</c> when the user runs the command. Help marks the command <c>[deprecated]</c>.
 */
export function Command_deprecated(message, command) {
    return new Command$1(command.Name, command.Description, command.Aliases, command.Examples, command.Hidden, message, command.IsDefault, command.StopAtFirstPositional, command.Node);
}

/**
 * Runs the command when the user gives its group, or the CLI, no command name. Help marks it <c>[default]</c>.
 * 
 * The command also runs when the first token is not a command name. That token goes to the command.
 */
export function Command_asDefault(command) {
    return new Command$1(command.Name, command.Description, command.Aliases, command.Examples, command.Hidden, command.Deprecated, true, command.StopAtFirstPositional, command.Node);
}

/**
 * Reads all the tokens after the first positional value as positional values, also the tokens that start with <c>-</c>.
 */
export function Command_stopParsingAtFirstPositional(command) {
    return new Command$1(command.Name, command.Description, command.Aliases, command.Examples, command.Hidden, command.Deprecated, command.IsDefault, true, command.Node);
}

/**
 * True when <c>text</c> is the name or an alias of the command.
 */
export function Command_matches(text, command) {
    if (command.Name === text) {
        return true;
    }
    else {
        return exists((alias) => (alias === text), command.Aliases);
    }
}

/**
 * Attaches a handler to a command. Run the CLI with <c>Cli.runHandlers</c>.
 */
export function Command_handle(handler, command) {
    return Command_map((value) => ((globals) => ((cancellationToken) => handler(globals, value, cancellationToken))), command);
}

