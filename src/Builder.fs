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
    /// Gives a compiler error: an argument needs a final function (<c>Argument.required</c>,
    /// <c>Argument.optional</c>, <c>Argument.defaultTo</c>, <c>Argument.many</c> or <c>Argument.atLeastOne</c>).
    /// </summary>
    [<CompilerMessage("An argument needs a final function: pipe it into Argument.required, Argument.optional, Argument.defaultTo, Argument.many or Argument.atLeastOne",
                      10002,
                      IsError = true)>]
    member _.Source(_: ArgumentDefinition<'T>) : Args<'T> =
        invalidOp "Argument needs a final function"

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

    // Native AOT fails at runtime on 6 or more values merged only with MergeSources.
    /// <summary>
    /// Combines 3 definitions.
    /// </summary>
    /// <param name="first">The first definition.</param>
    /// <param name="second">The second definition.</param>
    /// <param name="third">The third definition.</param>
    member this.MergeSources3
        (first: Args<'A>, second: Args<'B>, third: Args<'C>)
        : Args<'A * 'B * 'C>
        =
        Args.map2
            (fun firstValue (secondValue, thirdValue) -> firstValue, secondValue, thirdValue)
            first
            (this.MergeSources(second, third))

    /// <summary>
    /// Combines 4 definitions.
    /// </summary>
    /// <param name="first">The first definition.</param>
    /// <param name="second">The second definition.</param>
    /// <param name="third">The third definition.</param>
    /// <param name="fourth">The fourth definition.</param>
    member this.MergeSources4
        (first: Args<'A>, second: Args<'B>, third: Args<'C>, fourth: Args<'D>)
        : Args<'A * 'B * 'C * 'D>
        =
        Args.map2
            (fun firstValue (secondValue, thirdValue, fourthValue) ->
                firstValue, secondValue, thirdValue, fourthValue
            )
            first
            (this.MergeSources3(second, third, fourth))

    /// <summary>
    /// Combines 5 definitions.
    /// </summary>
    /// <param name="first">The first definition.</param>
    /// <param name="second">The second definition.</param>
    /// <param name="third">The third definition.</param>
    /// <param name="fourth">The fourth definition.</param>
    /// <param name="fifth">The fifth definition.</param>
    member this.MergeSources5
        (first: Args<'A>, second: Args<'B>, third: Args<'C>, fourth: Args<'D>, fifth: Args<'E>)
        : Args<'A * 'B * 'C * 'D * 'E>
        =
        Args.map2
            (fun firstValue (secondValue, thirdValue, fourthValue, fifthValue) ->
                firstValue, secondValue, thirdValue, fourthValue, fifthValue
            )
            first
            (this.MergeSources4(second, third, fourth, fifth))

    /// <summary>
    /// Combines 6 definitions.
    /// </summary>
    /// <param name="first">The first definition.</param>
    /// <param name="second">The second definition.</param>
    /// <param name="third">The third definition.</param>
    /// <param name="fourth">The fourth definition.</param>
    /// <param name="fifth">The fifth definition.</param>
    /// <param name="sixth">The sixth definition.</param>
    member this.MergeSources6
        (
            first: Args<'A>,
            second: Args<'B>,
            third: Args<'C>,
            fourth: Args<'D>,
            fifth: Args<'E>,
            sixth: Args<'F>
        )
        : Args<'A * 'B * 'C * 'D * 'E * 'F>
        =
        Args.map2
            (fun firstValue (secondValue, thirdValue, fourthValue, fifthValue, sixthValue) ->
                firstValue, secondValue, thirdValue, fourthValue, fifthValue, sixthValue
            )
            first
            (this.MergeSources5(second, third, fourth, fifth, sixth))

    /// <summary>
    /// Combines 7 definitions.
    /// </summary>
    /// <param name="first">The first definition.</param>
    /// <param name="second">The second definition.</param>
    /// <param name="third">The third definition.</param>
    /// <param name="fourth">The fourth definition.</param>
    /// <param name="fifth">The fifth definition.</param>
    /// <param name="sixth">The sixth definition.</param>
    /// <param name="seventh">The seventh definition.</param>
    member this.MergeSources7
        (
            first: Args<'A>,
            second: Args<'B>,
            third: Args<'C>,
            fourth: Args<'D>,
            fifth: Args<'E>,
            sixth: Args<'F>,
            seventh: Args<'G>
        )
        : Args<'A * 'B * 'C * 'D * 'E * 'F * 'G>
        =
        Args.map2
            (fun
                firstValue
                (secondValue, thirdValue, fourthValue, fifthValue, sixthValue, seventhValue) ->
                firstValue,
                secondValue,
                thirdValue,
                fourthValue,
                fifthValue,
                sixthValue,
                seventhValue
            )
            first
            (this.MergeSources6(second, third, fourth, fifth, sixth, seventh))

    /// <summary>
    /// Combines 8 definitions.
    /// </summary>
    /// <param name="first">The first definition.</param>
    /// <param name="second">The second definition.</param>
    /// <param name="third">The third definition.</param>
    /// <param name="fourth">The fourth definition.</param>
    /// <param name="fifth">The fifth definition.</param>
    /// <param name="sixth">The sixth definition.</param>
    /// <param name="seventh">The seventh definition.</param>
    /// <param name="eighth">The eighth definition.</param>
    member this.MergeSources8
        (
            first: Args<'A>,
            second: Args<'B>,
            third: Args<'C>,
            fourth: Args<'D>,
            fifth: Args<'E>,
            sixth: Args<'F>,
            seventh: Args<'G>,
            eighth: Args<'H>
        )
        : Args<'A * 'B * 'C * 'D * 'E * 'F * 'G * 'H>
        =
        Args.map2
            (fun
                firstValue
                (secondValue,
                 thirdValue,
                 fourthValue,
                 fifthValue,
                 sixthValue,
                 seventhValue,
                 eighthValue) ->
                firstValue,
                secondValue,
                thirdValue,
                fourthValue,
                fifthValue,
                sixthValue,
                seventhValue,
                eighthValue
            )
            first
            (this.MergeSources7(second, third, fourth, fifth, sixth, seventh, eighth))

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
