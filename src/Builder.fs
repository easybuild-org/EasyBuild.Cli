namespace EasyBuild.Cli

/// The builder of the <c>args { }</c> computation expression.
///
/// Write <c>let!</c> for the first value and <c>and!</c> for the next values.
type ArgsBuilder() =
    /// <summary>
    /// Uses an <c>Args&lt;'T&gt;</c> as it is.
    /// </summary>
    /// <param name="args">The options and arguments.</param>
    member _.Source(args: Args<'T>) : Args<'T> = args

    /// <summary>
    /// Uses an option without a final function as an optional option.
    /// </summary>
    /// <param name="definition">The definition.</param>
    member _.Source(definition: OptionDefinition<'T>) : Args<'T option> =
        CliOption.optional definition

    /// <summary>
    /// Uses a flag without a final function as <c>Flag.bool</c>.
    /// </summary>
    /// <param name="definition">The definition.</param>
    member _.Source(definition: FlagDefinition) : Args<bool> = Flag.bool definition

    /// <summary>
    /// Transforms the result.
    /// </summary>
    /// <param name="args">The options and arguments.</param>
    /// <param name="mapping">The function that gives the result.</param>
    member _.BindReturn(args: Args<'T>, mapping: 'T -> 'U) : Args<'U> = Args.map mapping args

    /// <summary>
    /// Combines two definitions.
    /// </summary>
    /// <param name="first">The first definition.</param>
    /// <param name="second">The second definition.</param>
    member _.MergeSources(first: Args<'A>, second: Args<'B>) : Args<'A * 'B> =
        Args.map2 (fun firstValue secondValue -> firstValue, secondValue) first second

    /// Gives a compiler error: the values of <c>args { }</c> cannot depend on each other.
    [<CompilerMessage("The values of 'args { }' cannot depend on each other: write 'and!' instead of 'let!' for every value after the first",
                      10001,
                      IsError = true)>]
    member _.Bind(_: Args<'T>, _: 'T -> Args<'U>) : Args<'U> = invalidOp "Args has no Bind"

    /// <summary>
    /// Gives a value and reads no option or argument.
    /// </summary>
    /// <param name="value">The result.</param>
    member _.Return(value: 'T) : Args<'T> = Args.succeed value

/// Opens the <c>args { }</c> computation expression.
[<AutoOpen>]
module ArgsBuilder =

    /// Builds an <c>Args&lt;'T&gt;</c> from options, flags and arguments.
    let args = ArgsBuilder()
