
import { class_type } from "fable-library-js/Reflection.js";
import { Flag_bool, CliOption_optional } from "./Options.js";
import { Operators_InvalidOp } from "fable-library-js/FSharp.Core.js";
import { Args_succeed, Args_map2, Args_map } from "./Args.js";

/**
 * The builder of the <c>args { }</c> computation expression.
 * 
 * Write <c>let!</c> for the first value and <c>and!</c> for the next values.
 */
export class ArgsBuilder {
    constructor() {
    }
}

export function ArgsBuilder_$reflection() {
    return class_type("EasyBuild.Cli.ArgsBuilder", undefined, ArgsBuilder);
}

export function ArgsBuilder_$ctor() {
    return new ArgsBuilder();
}

/**
 * Uses an <c>Args<'T></c> as it is.
 */
export function ArgsBuilder__Source_FD6C9ED(_, args) {
    return args;
}

/**
 * Uses an option without a final function as an optional option.
 */
export function ArgsBuilder__Source_3AE7C67C(_, definition) {
    return CliOption_optional(definition);
}

/**
 * Uses a flag without a final function as <c>Flag.bool</c>.
 */
export function ArgsBuilder__Source_79AD1F02(_, definition) {
    return Flag_bool(definition);
}

/**
 * Gives a compiler error: an argument needs a final function (<c>Argument.required</c>,
 * <c>Argument.optional</c>, <c>Argument.defaultTo</c>, <c>Argument.many</c> or <c>Argument.atLeastOne</c>).
 */
export function ArgsBuilder__Source_4C21D14C(_, _arg) {
    throw Operators_InvalidOp("Argument needs a final function");
}

/**
 * Transforms the result.
 */
export function ArgsBuilder__BindReturn_76FB0A5B(_, args, mapping) {
    return Args_map(mapping, args);
}

/**
 * Combines two definitions.
 */
export function ArgsBuilder__MergeSources_566CE60(_, first, second) {
    return Args_map2((firstValue, secondValue) => [firstValue, secondValue], first, second);
}

/**
 * Combines 3 definitions.
 */
export function ArgsBuilder__MergeSources3_Z4269AC73(this$, first, second, third) {
    return Args_map2((firstValue, tupledArg) => [firstValue, tupledArg[0], tupledArg[1]], first, ArgsBuilder__MergeSources_566CE60(this$, second, third));
}

/**
 * Combines 4 definitions.
 */
export function ArgsBuilder__MergeSources4_7FB60CC0(this$, first, second, third, fourth) {
    return Args_map2((firstValue, tupledArg) => [firstValue, tupledArg[0], tupledArg[1], tupledArg[2]], first, ArgsBuilder__MergeSources3_Z4269AC73(this$, second, third, fourth));
}

/**
 * Combines 5 definitions.
 */
export function ArgsBuilder__MergeSources5_79A16D2D(this$, first, second, third, fourth, fifth) {
    return Args_map2((firstValue, tupledArg) => [firstValue, tupledArg[0], tupledArg[1], tupledArg[2], tupledArg[3]], first, ArgsBuilder__MergeSources4_7FB60CC0(this$, second, third, fourth, fifth));
}

/**
 * Combines 6 definitions.
 */
export function ArgsBuilder__MergeSources6_Z5DE624E0(this$, first, second, third, fourth, fifth, sixth) {
    return Args_map2((firstValue, tupledArg) => [firstValue, tupledArg[0], tupledArg[1], tupledArg[2], tupledArg[3], tupledArg[4]], first, ArgsBuilder__MergeSources5_79A16D2D(this$, second, third, fourth, fifth, sixth));
}

/**
 * Combines 7 definitions.
 */
export function ArgsBuilder__MergeSources7_Z157C0933(this$, first, second, third, fourth, fifth, sixth, seventh) {
    return Args_map2((firstValue, tupledArg) => [firstValue, tupledArg[0], tupledArg[1], tupledArg[2], tupledArg[3], tupledArg[4], tupledArg[5]], first, ArgsBuilder__MergeSources6_Z5DE624E0(this$, second, third, fourth, fifth, sixth, seventh));
}

/**
 * Combines 8 definitions.
 */
export function ArgsBuilder__MergeSources8_34D41980(this$, first, second, third, fourth, fifth, sixth, seventh, eighth) {
    return Args_map2((firstValue, tupledArg) => [firstValue, tupledArg[0], tupledArg[1], tupledArg[2], tupledArg[3], tupledArg[4], tupledArg[5], tupledArg[6]], first, ArgsBuilder__MergeSources7_Z157C0933(this$, second, third, fourth, fifth, sixth, seventh, eighth));
}

/**
 * Gives a compiler error: the values of <c>args { }</c> cannot depend on each other.
 */
export function ArgsBuilder__Bind_7B2C8773(_, _arg, _arg_1) {
    throw Operators_InvalidOp("Args has no Bind");
}

/**
 * Gives a value and reads no option or argument.
 */
export function ArgsBuilder__Return_1505(_, value) {
    return Args_succeed(value);
}

export const ArgsBuilderModule_args = ArgsBuilder_$ctor();

