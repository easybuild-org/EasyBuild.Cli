module Docs.Site

open System.IO
open Feliz.ViewEngine
open Nacara.Core
open Nacara.Plugins
open Nacara.Theme

let apiOptions =
    { FSharpApi.defaults with
        Root = "reference"
        Title = "API reference"
        WarnOnUndocumented = true
        Sources =
            [
                let beside =
                    System.Reflection.Assembly.GetExecutingAssembly().Location
                    |> Path.GetDirectoryName

                FSharpApiSource.create (Path.Combine(beside, "EasyBuild.Cli.dll"))
            ]
    }

let theme =
    Theme.defaults
    |> Theme.navbar
        [
            NavbarSection("Guide", "guide", "guide/getting-started.md")
            NavbarSection("API reference", "reference", "/reference/")
        ]
    |> Theme.navbarEnd
        [
            NavbarDynamicWidget Search.trigger
            NavbarIcon("GitHub", "https://github.com/easybuild-org/EasyBuild.Cli", Icons.github)
        ]
    |> Theme.menu
        "guide"
        [
            Menu.section "Getting started" [ Menu.page "guide/getting-started.md" ]
            Menu.section
                "Defining a CLI"
                [
                    Menu.page "guide/options-and-arguments.md"
                    Menu.page "guide/values.md"
                    Menu.page "guide/combining.md"
                    Menu.page "guide/commands.md"
                ]
            Menu.section
                "Running a CLI"
                [
                    Menu.page "guide/running.md"
                    Menu.page "guide/testing.md"
                    Menu.page "guide/javascript.md"
                ]
            Menu.section
                "What the user sees"
                [
                    Menu.page "guide/help.md"
                    Menu.page "guide/errors.md"
                    Menu.page "guide/completion.md"
                ]
            Menu.section
                "Rules"
                [
                    Menu.page "guide/parsing-rules.md"
                    Menu.page "guide/verification.md"
                ]
            Menu.section "Recipes" [ Menu.page "guide/recipes.md" ]
        ]
    |> Theme.editUrl "https://github.com/easybuild-org/EasyBuild.Cli/edit/main/docs"
    |> Theme.footer (
        Html.div
            [
                prop.className "site-footer"
                prop.children
                    [
                        Html.a
                            [
                                prop.className "site-footer__author"
                                prop.href "https://mangelmaxime.fr/"
                                prop.children
                                    [
                                        Html.img
                                            [
                                                prop.src "/EasyBuild.Cli/mangelmaxime.svg"
                                                prop.alt ""
                                                prop.width 28
                                                prop.height 28
                                            ]
                                        Html.text "Maxime Mangel"
                                    ]
                            ]
                        Html.span [ prop.className "site-footer__divider" ]
                        Html.span
                            [
                                Html.text "Built with "
                                Html.a
                                    [
                                        prop.href "https://mangelmaxime.github.io/Nacara/"
                                        prop.text "Nacara"
                                    ]
                            ]
                    ]
            ]
    )
    |> Theme.css
        """
[data-section="reference"] { --nacara-sidebar-width: 20rem; }
.nacara-live .nacara-live__frame, .nacara-live__frame { height: 24rem; background: var(--nacara-bg); }
.nacara-live__pane { max-height: 30rem; }
.site-footer { display: flex; flex-wrap: wrap; justify-content: center; align-items: center; gap: 1.5rem; font-size: 1rem; }
.site-footer__author { display: inline-flex; align-items: center; gap: 0.6rem; font-weight: 600; }
.site-footer__divider { width: 1px; height: 1.5rem; background: var(--nacara-border); }
"""

let reference =
    FSharpApi.collection "reference" DocFrontMatter.decoder apiOptions
    |> Collection.title _.Title
    |> Collection.layout (Theme.layout theme)

let site =
    Site.create "EasyBuild.Cli"
    |> Site.description "Describe, parse and document command line interfaces in F#"
    |> Site.origin "https://easybuild-org.github.io"
    |> Site.baseUrl "/EasyBuild.Cli/"
    |> Site.output "output"
    |> Site.staticFiles "static"
    |> Site.stylesheet "assets/landing.css"
    |> Markdown.register
    |> TreeSitter.registerWith (TreeSitter.browser [ "fsharp" ])
    |> LiveExample.registerWith (
        LiveExample.preset (
            LiveExamplePreset.create "cli"
            |> LiveExamplePreset.project "live/Live.fsproj"
            // The Fable of the browser is too old for the fable-disable comments.
            |> LiveExamplePreset.property "TreatWarningsAsErrors" "false"
            |> LiveExamplePreset.css "live/terminal.css"
            |> LiveExamplePreset.template "live/terminal.html"
            |> LiveExamplePreset.asDefault
        )
        >> LiveExample.tab ResultTab
        >> LiveExample.highlighting LiveExampleHighlighting.TreeSitterHighlighting
    )
    |> Search.register
    |> Sitemap.register
    |> FSharpApi.register apiOptions
    |> LinkValidator.registerWith (
        LinkValidator.checkExternal (
            System.Environment.GetEnvironmentVariable "NACARA_CHECK_LINKS" = "1"
        )
    )
    |> LightningCss.register
    |> Nuglify.minifyHtml
    |> GitHubPages.register
    |> Theme.register theme
    |> Site.collection (Theme.docs theme "content")
    |> Site.collection reference

[<EntryPoint>]
let main argv = Nacara.run site argv
