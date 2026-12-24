
import { CliProblemKind, CliProblem } from "./Definition.js";
import { ofSeq, empty, singleton, cons, fold, head, tail, isEmpty, contains, choose, collect, append, filter, map } from "fable-library-js/List.js";
import { List_distinct, List_except, List_countBy } from "fable-library-js/Seq2.js";
import { disposeSafe, stringHash, getEnumerator, structuralHash, equals } from "fable-library-js/Util.js";
import { ItemModule_rest, ItemModule_key, ItemModule_arguments, ItemModule_flatten, OptionMetadataModule_negation, OptionMetadataModule_names, ItemModule_options } from "./Advanced.js";
import { BuiltIn_tryRootCommand, BuiltIn_completeCommand, BuiltIn_shortHelp, BuiltIn_options, BuiltIn_optionName } from "./BuiltIn.js";
import { isNullOrWhiteSpace, join, startsWith } from "fable-library-js/String.js";
import { value as value_1 } from "fable-library-js/Option.js";

export function cli(cli_1) {
    const problems = [];
    const report = (path, kind) => {
        void (problems.push(new CliProblem(path, kind)));
    };
    const duplicates = (values) => map((tuple) => tuple[0], filter((tupledArg) => (tupledArg[1] > 1), List_countBy((x) => x, values, {
        Equals: equals,
        GetHashCode: (x_1) => (structuralHash(x_1) | 0),
    })));
    const globalOptions = ItemModule_options(cli_1.Globals.Items);
    const checkNames = (path_1, ownOptions, inherited, namesCommand) => {
        const reserved = map(BuiltIn_optionName, BuiltIn_options(cli_1.Version != null, namesCommand));
        const all = append(inherited, ownOptions);
        const names = (list_4) => collect(OptionMetadataModule_names, list_4);
        const inheritedLongs = duplicates(names(inherited));
        const inheritedShorts = duplicates(choose((_arg_1) => _arg_1.Short, inherited));
        const enumerator = getEnumerator(List_except(inheritedLongs, duplicates(names(all)), {
            Equals: (x_2, y_1) => (x_2 === y_1),
            GetHashCode: (x_2) => (stringHash(x_2) | 0),
        }));
        try {
            while (enumerator["System.Collections.IEnumerator.MoveNext"]()) {
                report(path_1, new CliProblemKind(/* DuplicateOption */ 0, [enumerator["System.Collections.Generic.IEnumerator`1.get_Current"]()]));
            }
        }
        finally {
            disposeSafe(enumerator);
        }
        const enumerator_1 = getEnumerator(List_except(inheritedShorts, duplicates(choose((_arg_2) => _arg_2.Short, all)), {
            Equals: (x_3, y_2) => (x_3 === y_2),
            GetHashCode: (x_3) => (stringHash(x_3) | 0),
        }));
        try {
            while (enumerator_1["System.Collections.IEnumerator.MoveNext"]()) {
                report(path_1, new CliProblemKind(/* DuplicateShortOption */ 1, [enumerator_1["System.Collections.Generic.IEnumerator`1.get_Current"]()]));
            }
        }
        finally {
            disposeSafe(enumerator_1);
        }
        const inheritedNames = names(inherited);
        const enumerator_2 = getEnumerator(all);
        try {
            while (enumerator_2["System.Collections.IEnumerator.MoveNext"]()) {
                const metadata_1 = enumerator_2["System.Collections.Generic.IEnumerator`1.get_Current"]();
                const enumerator_3 = getEnumerator(all);
                try {
                    while (enumerator_3["System.Collections.IEnumerator.MoveNext"]()) {
                        const other = enumerator_3["System.Collections.Generic.IEnumerator`1.get_Current"]();
                        if (!(contains(metadata_1.Long, inheritedNames, {
                            Equals: (x_4, y_3) => (x_4 === y_3),
                            GetHashCode: (x_4) => (stringHash(x_4) | 0),
                        }) && contains(other.Long, inheritedNames, {
                            Equals: (x_5, y_4) => (x_5 === y_4),
                            GetHashCode: (x_5) => (stringHash(x_5) | 0),
                        })) && other.Negatable) {
                            const enumerator_4 = getEnumerator(OptionMetadataModule_names(metadata_1));
                            try {
                                while (enumerator_4["System.Collections.IEnumerator.MoveNext"]()) {
                                    const name_1 = enumerator_4["System.Collections.Generic.IEnumerator`1.get_Current"]();
                                    const enumerator_5 = getEnumerator(OptionMetadataModule_names(other));
                                    try {
                                        while (enumerator_5["System.Collections.IEnumerator.MoveNext"]()) {
                                            const otherName = enumerator_5["System.Collections.Generic.IEnumerator`1.get_Current"]();
                                            if (name_1 === OptionMetadataModule_negation(otherName)) {
                                                report(path_1, new CliProblemKind(/* UnreachableOption */ 9, [name_1, otherName]));
                                            }
                                        }
                                    }
                                    finally {
                                        disposeSafe(enumerator_5);
                                    }
                                }
                            }
                            finally {
                                disposeSafe(enumerator_4);
                            }
                        }
                    }
                }
                finally {
                    disposeSafe(enumerator_3);
                }
            }
        }
        finally {
            disposeSafe(enumerator_2);
        }
        const enumerator_6 = getEnumerator(ownOptions);
        try {
            while (enumerator_6["System.Collections.IEnumerator.MoveNext"]()) {
                let implicitValue;
                const metadata_2 = enumerator_6["System.Collections.Generic.IEnumerator`1.get_Current"]();
                const enumerator_7 = getEnumerator(OptionMetadataModule_names(metadata_2));
                try {
                    while (enumerator_7["System.Collections.IEnumerator.MoveNext"]()) {
                        const name_2 = enumerator_7["System.Collections.Generic.IEnumerator`1.get_Current"]();
                        if (((!startsWith(name_2, "--", 4) ? true : (name_2.length < 3)) ? true : (name_2.indexOf("=") >= 0)) ? true : (name_2.indexOf(" ") >= 0)) {
                            report(path_1, new CliProblemKind(/* InvalidOptionName */ 3, [name_2]));
                        }
                        if (contains(name_2, reserved, {
                            Equals: (x_6, y_5) => (x_6 === y_5),
                            GetHashCode: (x_6) => (stringHash(x_6) | 0),
                        })) {
                            report(path_1, new CliProblemKind(/* ReservedOption */ 2, [name_2]));
                        }
                    }
                }
                finally {
                    disposeSafe(enumerator_7);
                }
                if (equals(metadata_2.Short, "-")) {
                    report(path_1, new CliProblemKind(/* InvalidOptionName */ 3, ["--"]));
                }
                if (equals(metadata_2.Short, BuiltIn_shortHelp)) {
                    report(path_1, new CliProblemKind(/* ReservedOption */ 2, ["-h"]));
                }
                if (((equals(metadata_2.DefaultState, true) && !metadata_2.Negatable) && (metadata_2.EnvironmentVariable == null)) && (metadata_2.ConfigurationKey == null)) {
                    report(path_1, new CliProblemKind(/* UnnegatableDefaultTrue */ 10, [metadata_2.Long]));
                }
                const enumerator_8 = getEnumerator(List_distinct(metadata_2.ValueMistakes, {
                    Equals: (x_7, y_6) => (x_7 === y_6),
                    GetHashCode: (x_7) => (stringHash(x_7) | 0),
                }));
                try {
                    while (enumerator_8["System.Collections.IEnumerator.MoveNext"]()) {
                        report(path_1, new CliProblemKind(/* InvalidValue */ 17, [metadata_2.Long, enumerator_8["System.Collections.Generic.IEnumerator`1.get_Current"]()]));
                    }
                }
                finally {
                    disposeSafe(enumerator_8);
                }
                const matchValue = metadata_2.ImplicitValue;
                let matchResult, implicitValue_1;
                if (matchValue != null) {
                    if ((implicitValue = ((typeof matchValue === "string") ? matchValue : value_1(matchValue)), !isEmpty(metadata_2.Choices) && !contains(implicitValue, metadata_2.Choices, {
                        Equals: (x_8, y_7) => (x_8 === y_7),
                        GetHashCode: (x_8) => (stringHash(x_8) | 0),
                    }))) {
                        matchResult = 0;
                        implicitValue_1 = ((typeof matchValue === "string") ? matchValue : value_1(matchValue));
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
                        report(path_1, new CliProblemKind(/* InvalidValue */ 17, [metadata_2.Long, `implicit value: '${implicitValue_1 || ""}' is not one of: ${join(", ", metadata_2.Choices) || ""}`]));
                        break;
                    }
                }
                if ((metadata_2.ImplicitValue != null) && (metadata_2.RestName != null)) {
                    report(path_1, new CliProblemKind(/* InvalidValue */ 17, [metadata_2.Long, "a rest option cannot have an implicit value"]));
                }
            }
        }
        finally {
            disposeSafe(enumerator_6);
        }
    };
    const checkLeaf = (path_3, items_2, namesCommand_1) => {
        checkNames(path_3, ItemModule_options(items_2), globalOptions, namesCommand_1);
        const path_2 = path_3;
        const items = items_2;
        const positionals = filter((_arg_3) => {
            switch (_arg_3.tag) {
                case 1:
                case 2:
                    return true;
                default:
                    return false;
            }
        }, ItemModule_flatten(items));
        const checkLast = (positionals_1_mut) => {
            checkLast:
            while (true) {
                const positionals_1 = positionals_1_mut;
                let matchResult_1, metadata_3, rest, name_3, rest_1, rest_2;
                if (!isEmpty(positionals_1)) {
                    if (isEmpty(tail(positionals_1))) {
                        matchResult_1 = 0;
                    }
                    else {
                        switch (head(positionals_1).tag) {
                            case 1: {
                                matchResult_1 = 1;
                                metadata_3 = head(positionals_1).fields[0];
                                rest = tail(positionals_1);
                                break;
                            }
                            case 2: {
                                matchResult_1 = 2;
                                name_3 = head(positionals_1).fields[0];
                                rest_1 = tail(positionals_1);
                                break;
                            }
                            default: {
                                matchResult_1 = 3;
                                rest_2 = tail(positionals_1);
                            }
                        }
                    }
                }
                else {
                    matchResult_1 = 0;
                }
                switch (matchResult_1) {
                    case 0: {
                        break;
                    }
                    case 1: {
                        if (metadata_3.Repeatable) {
                            report(path_2, new CliProblemKind(/* NotLast */ 5, [metadata_3.Name]));
                        }
                        positionals_1_mut = rest;
                        continue checkLast;
                        break;
                    }
                    case 2: {
                        report(path_2, new CliProblemKind(/* NotLast */ 5, [name_3]));
                        positionals_1_mut = rest_1;
                        continue checkLast;
                        break;
                    }
                    case 3: {
                        positionals_1_mut = rest_2;
                        continue checkLast;
                        break;
                    }
                }
                break;
            }
        };
        checkLast(positionals);
        const checkOrder = (seenOptional, items_1) => fold((seenOptional_1, item) => {
            switch (item.tag) {
                case 5:
                    return checkOrder(seenOptional_1, item.fields[1]);
                case 4: {
                    const children_1 = item.fields[0];
                    if (checkOrder(seenOptional_1, children_1)) {
                        return true;
                    }
                    else {
                        return !isEmpty(ItemModule_arguments(children_1));
                    }
                }
                case 3:
                    return fold((seenOptional_3, alternative) => {
                        if (checkOrder(seenOptional_3, alternative)) {
                            return true;
                        }
                        else {
                            return !isEmpty(ItemModule_arguments(alternative));
                        }
                    }, seenOptional_1, item.fields[0]);
                case 0:
                case 2:
                    return seenOptional_1;
                default: {
                    const metadata_4 = item.fields[0];
                    if (metadata_4.Required && seenOptional_1) {
                        report(path_2, new CliProblemKind(/* RequiredAfterOptional */ 4, [metadata_4.Name]));
                    }
                    if (seenOptional_1 ? true : !metadata_4.Required) {
                        return true;
                    }
                    else {
                        return metadata_4.Repeatable;
                    }
                }
            }
        }, seenOptional, items_1);
        checkOrder(false, items);
        const positionalNames = choose(ItemModule_key, positionals);
        const enumerator_9 = getEnumerator(List_distinct(positionalNames, {
            Equals: (x_9, y_8) => (x_9 === y_8),
            GetHashCode: (x_9) => (stringHash(x_9) | 0),
        }));
        try {
            while (enumerator_9["System.Collections.IEnumerator.MoveNext"]()) {
                const name_4 = enumerator_9["System.Collections.Generic.IEnumerator`1.get_Current"]();
                if (isNullOrWhiteSpace(name_4)) {
                    report(path_2, new CliProblemKind(/* InvalidArgumentName */ 8, [name_4]));
                }
            }
        }
        finally {
            disposeSafe(enumerator_9);
        }
        const enumerator_10 = getEnumerator(duplicates(positionalNames));
        try {
            while (enumerator_10["System.Collections.IEnumerator.MoveNext"]()) {
                const name_5 = enumerator_10["System.Collections.Generic.IEnumerator`1.get_Current"]();
                if (!isNullOrWhiteSpace(name_5)) {
                    report(path_2, new CliProblemKind(/* DuplicateArgument */ 7, [name_5]));
                }
            }
        }
        finally {
            disposeSafe(enumerator_10);
        }
        const enumerator_11 = getEnumerator(ItemModule_arguments(items_2));
        try {
            while (enumerator_11["System.Collections.IEnumerator.MoveNext"]()) {
                const argument = enumerator_11["System.Collections.Generic.IEnumerator`1.get_Current"]();
                const enumerator_12 = getEnumerator(List_distinct(argument.ValueMistakes, {
                    Equals: (x_10, y_9) => (x_10 === y_9),
                    GetHashCode: (x_10) => (stringHash(x_10) | 0),
                }));
                try {
                    while (enumerator_12["System.Collections.IEnumerator.MoveNext"]()) {
                        report(path_3, new CliProblemKind(/* InvalidValue */ 17, [argument.Name, enumerator_12["System.Collections.Generic.IEnumerator`1.get_Current"]()]));
                    }
                }
                finally {
                    disposeSafe(enumerator_12);
                }
            }
        }
        finally {
            disposeSafe(enumerator_11);
        }
    };
    const checkGroup = (path_4, commands) => {
        const names_1 = collect((command) => cons(command.Name, command.Aliases), commands);
        const enumerator_13 = getEnumerator(names_1);
        try {
            while (enumerator_13["System.Collections.IEnumerator.MoveNext"]()) {
                const name_6 = enumerator_13["System.Collections.Generic.IEnumerator`1.get_Current"]();
                if ((isNullOrWhiteSpace(name_6) ? true : startsWith(name_6, "-", 4)) ? true : (name_6.indexOf(" ") >= 0)) {
                    report(path_4, new CliProblemKind(/* InvalidCommandName */ 12, [name_6]));
                }
            }
        }
        finally {
            disposeSafe(enumerator_13);
        }
        const enumerator_14 = getEnumerator(duplicates(names_1));
        try {
            while (enumerator_14["System.Collections.IEnumerator.MoveNext"]()) {
                report(path_4, new CliProblemKind(/* DuplicateCommand */ 13, [enumerator_14["System.Collections.Generic.IEnumerator`1.get_Current"]()]));
            }
        }
        finally {
            disposeSafe(enumerator_14);
        }
        const matchValue_1 = filter((_arg_4) => _arg_4.IsDefault, commands);
        let matchResult_2, defaults;
        if (!isEmpty(matchValue_1)) {
            if (!isEmpty(tail(matchValue_1))) {
                matchResult_2 = 0;
                defaults = matchValue_1;
            }
            else {
                matchResult_2 = 1;
            }
        }
        else {
            matchResult_2 = 1;
        }
        switch (matchResult_2) {
            case 0: {
                report(path_4, new CliProblemKind(/* MultipleDefaultCommands */ 16, [map((_arg_5) => _arg_5.Name, defaults)]));
                break;
            }
        }
        if (isEmpty(path_4)) {
            const enumerator_15 = getEnumerator(names_1);
            try {
                while (enumerator_15["System.Collections.IEnumerator.MoveNext"]()) {
                    const name_8 = enumerator_15["System.Collections.Generic.IEnumerator`1.get_Current"]();
                    if ((name_8 === BuiltIn_completeCommand) ? true : (BuiltIn_tryRootCommand(cli_1.HelpCommand, name_8) != null)) {
                        report(path_4, new CliProblemKind(/* ReservedCommand */ 14, [name_8]));
                    }
                }
            }
            finally {
                disposeSafe(enumerator_15);
            }
        }
        const enumerator_16 = getEnumerator(commands);
        try {
            while (enumerator_16["System.Collections.IEnumerator.MoveNext"]()) {
                const command_1 = enumerator_16["System.Collections.Generic.IEnumerator`1.get_Current"]();
                const commandPath = append(path_4, singleton(command_1.Name));
                const matchValue_2 = command_1.Node;
                if (matchValue_2.tag === 1) {
                    if (isEmpty(matchValue_2.fields[0])) {
                        report(commandPath, CliProblemKind.EmptyGroup);
                    }
                    else {
                        checkGroup(commandPath, matchValue_2.fields[0]);
                    }
                }
                else {
                    checkLeaf(commandPath, matchValue_2.fields[0].Items, true);
                }
            }
        }
        finally {
            disposeSafe(enumerator_16);
        }
    };
    if (isNullOrWhiteSpace(cli_1.Name)) {
        report(empty(), new CliProblemKind(/* InvalidCliName */ 11, [cli_1.Name]));
    }
    checkNames(empty(), globalOptions, empty(), false);
    const enumerator_17 = getEnumerator(ItemModule_arguments(cli_1.Globals.Items));
    try {
        while (enumerator_17["System.Collections.IEnumerator.MoveNext"]()) {
            report(empty(), new CliProblemKind(/* GlobalArgument */ 6, [enumerator_17["System.Collections.Generic.IEnumerator`1.get_Current"]().Name]));
        }
    }
    finally {
        disposeSafe(enumerator_17);
    }
    const matchValue_3 = ItemModule_rest(cli_1.Globals.Items);
    if (matchValue_3 == null) {
    }
    else {
        report(empty(), new CliProblemKind(/* GlobalArgument */ 6, [(typeof matchValue_3 === "string") ? matchValue_3 : value_1(matchValue_3)]));
    }
    const matchValue_4 = cli_1.Root;
    if (matchValue_4.tag === 0) {
        checkLeaf(empty(), matchValue_4.fields[0].Items, false);
    }
    else {
        checkGroup(empty(), matchValue_4.fields[0]);
    }
    return ofSeq(problems);
}

