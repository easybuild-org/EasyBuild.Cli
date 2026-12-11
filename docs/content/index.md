---
title: EasyBuild.Cli
description: Describe, parse and document command line interfaces in F#
layout: splash
---

<div class="home">
<section class="home-intro">

<h1 class="home-title">EasyBuild.Cli</h1>

<p class="home-lede">Describe your command line in F# and get the parser, the help, the error messages and the shell completion.</p>

<p class="home-platforms">Runs on .NET, Native AOT included, and on Node.js through Fable.</p>

<p class="home-actions">
<a class="home-button home-button--primary" href="/EasyBuild.Cli/guide/getting-started/">Get started</a>
<a class="home-button" href="/EasyBuild.Cli/reference/">API reference</a>
</p>

</section>

<section class="home-example">

<div class="home-example__code">

```fsharp title="Program.fs"
let project =
    Argument.create "<PROJECT>" Value.file
    |> Argument.withHelp "Project file to build"
    |> Argument.required

let configuration =
    Value.choice [ "debug", Debug; "release", Release ]
    |> CliOption.create "--config"
    |> CliOption.withShort 'c'
    |> CliOption.withHelp "Build configuration"
    |> CliOption.defaultTo Debug

let verbose =
    Flag.create "--verbose"
    |> Flag.withShort 'v'
    |> Flag.withHelp "Show more output"

let build =
    args {
        let! project = project
        and! configuration = configuration
        and! verbose = verbose
        return Build(project, configuration, verbose)
    }
    |> Command.create "build"
    |> Command.withHelp "Build the project"
```

</div>

<figure class="home-terminal">
<figcaption>Terminal</figcaption>

<pre><span class="t-prompt">$</span> my-app build --help
Build the project

<span class="t-heading">Usage:</span> my-app build [OPTIONS] &lt;PROJECT&gt;

<span class="t-heading">Arguments:</span>
  <span class="t-label">&lt;PROJECT&gt;</span>  Project file to build

<span class="t-heading">Options:</span>
  <span class="t-label">-c, --config &lt;debug|release&gt;</span>  Build configuration [default: debug]
  <span class="t-label">-v, --verbose</span>                 Show more output
  <span class="t-label">-h, --help</span>                    Show help

<span class="t-prompt">$</span> my-app biuld
<span class="t-error">error:</span> unknown command 'biuld'
  my-app biuld
         <span class="t-pointer">^^^^^</span> <span class="t-hint">did you mean 'build'?</span>

<span class="t-heading">Usage:</span> my-app [OPTIONS] &lt;COMMAND&gt;
Run 'my-app --help' for more information.

<span class="t-prompt">$</span> my-app build -c <span class="t-muted">[Tab]</span>
debug  release

<span class="t-prompt">$</span> <span class="t-cursor"></span></pre>
</figure>

</section>


</div>
