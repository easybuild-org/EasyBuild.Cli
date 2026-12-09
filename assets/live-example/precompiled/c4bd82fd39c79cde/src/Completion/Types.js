
import { Record, Union } from "fable-library-js/Types.js";
import { list_type, record_type, string_type, union_type } from "fable-library-js/Reflection.js";

/**
 * Tells the shell what to do after it shows the candidates.
 */
export class CompletionDirective extends Union {
    constructor(tag, fields) {
        super();
        this.tag = tag;
        this.fields = fields;
    }
    cases() {
        return ["Default", "NoFiles", "Files", "Directories"];
    }
    static Default = new CompletionDirective(0, []);
    static NoFiles = new CompletionDirective(1, []);
    static Files = new CompletionDirective(2, []);
    static Directories = new CompletionDirective(3, []);
}

export function CompletionDirective_$reflection() {
    return union_type("EasyBuild.Cli.CompletionDirective", [], CompletionDirective, () => [[], [], [], []]);
}

export function CompletionDirectiveModule_name(directive) {
    switch (directive.tag) {
        case 1:
            return ":nofiles";
        case 2:
            return ":files";
        case 3:
            return ":directories";
        default:
            return ":default";
    }
}

/**
 * A text that completion offers.
 */
export class CompletionCandidate extends Record {
    constructor(Label, Description) {
        super();
        this.Label = Label;
        this.Description = Description;
    }
}

export function CompletionCandidate_$reflection() {
    return record_type("EasyBuild.Cli.CompletionCandidate", [], CompletionCandidate, () => [["Label", string_type], ["Description", string_type]]);
}

/**
 * The answer to a completion request.
 */
export class CompletionResult extends Record {
    constructor(Candidates, Directive, PathPrefix) {
        super();
        this.Candidates = Candidates;
        this.Directive = Directive;
        this.PathPrefix = PathPrefix;
    }
}

export function CompletionResult_$reflection() {
    return record_type("EasyBuild.Cli.CompletionResult", [], CompletionResult, () => [["Candidates", list_type(CompletionCandidate_$reflection())], ["Directive", CompletionDirective_$reflection()], ["PathPrefix", string_type]]);
}

