namespace EasyBuild.Cli

/// Tells the shell what to do after it shows the candidates.
[<RequireQualifiedAccess>]
type CompletionDirective =
    /// Show the candidates, then the default completion of the shell.
    | Default
    /// Show only the candidates.
    | NoFiles
    /// Complete file paths.
    | Files
    /// Complete directory paths.
    | Directories

[<RequireQualifiedAccess>]
module internal CompletionDirective =

    let name (directive: CompletionDirective) : string =
        match directive with
        | CompletionDirective.Default -> ":default"
        | CompletionDirective.NoFiles -> ":nofiles"
        | CompletionDirective.Files -> ":files"
        | CompletionDirective.Directories -> ":directories"

/// The answer to a completion request.
type CompletionResult =
    {
        /// The texts that completion offers.
        Candidates: CompletionCandidate list
        /// What the shell does after it shows the candidates.
        Directive: CompletionDirective
        /// The text before the path, when the directive completes paths. The shell completes the path after it.
        PathPrefix: string
    }
