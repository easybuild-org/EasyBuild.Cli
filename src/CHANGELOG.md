---
last_commit_released: 51303a90cdcf53531bb2ecac52b6b064dfc77ddb
pre_release: beta
name: EasyBuild.Cli
---

# Changelog

All notable changes to this project will be documented in this file.

This project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

This changelog is generated using [EasyBuild.ShipIt](https://github.com/easybuild-org/EasyBuild.ShipIt).

⚠ Only edit the front matter metadata at the top of this file. All other changes will be overwritten when a new release is created.

## 1.0.0-beta.1 - 2026-12-24

### 🏗️ Breaking changes

* Move CliRuntime.colored to TextStyle.colored (#8) ([2f7328a](https://github.com/easybuild-org/EasyBuild.Cli/commit/2f7328a9ba13ff09715d3f03fde825c72d05ad9d))
* Represent completion shells with a Shell union (#10) ([a6c7e33](https://github.com/easybuild-org/EasyBuild.Cli/commit/a6c7e3387869f8f51bd33332d1810c7e019c89c2))
* Move the parser metadata types to EasyBuild.Cli.Advanced (#14) ([e3268a4](https://github.com/easybuild-org/EasyBuild.Cli/commit/e3268a4556af733d1e045d6bba594a6ef551941e))
* Remove Cli.shells in favour of Shell.all (#28) ([bdf1cc6](https://github.com/easybuild-org/EasyBuild.Cli/commit/bdf1cc669622d55f42caada893bfe56cdfaded12))
* Make the option, flag and argument definitions opaque (#27) ([b1f34b3](https://github.com/easybuild-org/EasyBuild.Cli/commit/b1f34b358bab02520c24cb82d9b56d55a5dbf985))
* Name the configuration key in a missing option error (#29) ([ee9931e](https://github.com/easybuild-org/EasyBuild.Cli/commit/ee9931e6452a97d9dc2098334eb13a99cd585b9f))
* Show how to load and install the completion script (#30) ([eeec1d2](https://github.com/easybuild-org/EasyBuild.Cli/commit/eeec1d290636ed064b2c79ffca55d6768f4a460b))
* Separate the alternatives of Args.oneOf in help (#33) ([6ae3948](https://github.com/easybuild-org/EasyBuild.Cli/commit/6ae39486299ce29b44c79e027f02c633a2de3053))
* Stop wrapping the install commands in completion help (#38) ([0475ea2](https://github.com/easybuild-org/EasyBuild.Cli/commit/0475ea2f2e07f5443b7788454dd4e3b47f5fe024))
* Let a value completer give descriptions (#39) ([3dc7b3a](https://github.com/easybuild-org/EasyBuild.Cli/commit/3dc7b3ac8483c05d5cc5251c376c4feb12e5d6be))
* Rename HelpSection.Title to Heading (#48) ([3304ca3](https://github.com/easybuild-org/EasyBuild.Cli/commit/3304ca37d5c52e6c5afe12568809e369f67d5241))
* Add Args.tryMap and keep the type in Args.validate (#49) ([5ca6ad7](https://github.com/easybuild-org/EasyBuild.Cli/commit/5ca6ad73d839a80238288380c42e152381ebbedf))
* Split exception details out of CliRuntime.Verify (#50) ([a401e65](https://github.com/easybuild-org/EasyBuild.Cli/commit/a401e653b590139163b69c22d2744630e443cfa8))
* Make the record representations and Advanced internal (#51) ([51303a9](https://github.com/easybuild-org/EasyBuild.Cli/commit/51303a90cdcf53531bb2ecac52b6b064dfc77ddb))

### 🚀 Features

* Explain a bare Argument.create inside args { } (#7) ([8410975](https://github.com/easybuild-org/EasyBuild.Cli/commit/84109759b2b157b8f96f0572b61f33f4b490bd5e))
* Report a flag that defaults to true and cannot be turned off (#12) ([925fa71](https://github.com/easybuild-org/EasyBuild.Cli/commit/925fa71a25273148f55f33d7264c0534c00fbc94))
* Take the command line as a string seq in every entry point (#13) ([6309bcd](https://github.com/easybuild-org/EasyBuild.Cli/commit/6309bcdeb30c0bc6dd8d915f347734b36400288b))
* Suggest a close key and shorten long placeholders in Value.choice (#15) ([66a1230](https://github.com/easybuild-org/EasyBuild.Cli/commit/66a123052da1086e35a20f7be6a3e9eb1d91de92))
* Report more definition mistakes in Cli.verify (#17) ([1427a19](https://github.com/easybuild-org/EasyBuild.Cli/commit/1427a19fb34c73461200441d6514b79e5ccedba1))
* Add Argument.defaultTo and atLeastOne for arguments and options (#20) ([3d5bc1b](https://github.com/easybuild-org/EasyBuild.Cli/commit/3d5bc1bf999a45dc232fe7d93d3090dd8af9f483))
* Add option placeholder, hidden and deprecated modifiers (#21) ([7fddcbd](https://github.com/easybuild-org/EasyBuild.Cli/commit/7fddcbdb4a41cfc3f868055e96774be327da6f33))
* Add Value.tryMap (#32) ([ab80fbc](https://github.com/easybuild-org/EasyBuild.Cli/commit/ab80fbcd173176c17bf9a5fd60052f2f1d7b5e46))

### 🐞 Bug Fixes

* Show the Options section before the grouped sections in help (#11) ([92358e2](https://github.com/easybuild-org/EasyBuild.Cli/commit/92358e2357e8d08ab5f38caa68be5ab911854ca8))
* Stop -h from hiding unknown short options (#16) ([40046d2](https://github.com/easybuild-org/EasyBuild.Cli/commit/40046d2daec53de7c99fd2ad98d7bd23642492c1))
* Stop reporting a value option whose default is "on" (#19) ([438488b](https://github.com/easybuild-org/EasyBuild.Cli/commit/438488bbd90f13456bb83404715e3bb9761f3436))
* Accept `--version` after an option of the default command (#23) ([e16f4bc](https://github.com/easybuild-org/EasyBuild.Cli/commit/e16f4bcd5ddc7000a2fbc54bca91b5e88bb86846))
* Show help for `-h` bundled after a rest flag (#26) ([73e4167](https://github.com/easybuild-org/EasyBuild.Cli/commit/73e4167caf97e11390698494de1fed3d015c87d4))
* Name the given options in Args.oneOf errors (#25) ([877bcf8](https://github.com/easybuild-org/EasyBuild.Cli/commit/877bcf818658827720f5d1295f97c26e8f94d498))
* Print working install commands for a CLI name that is a path (#24) ([41881ce](https://github.com/easybuild-org/EasyBuild.Cli/commit/41881cefc0e8923d494e51283e61982bdc2c13da))
* Escape control characters in error messages (#35) ([fb7e4ba](https://github.com/easybuild-org/EasyBuild.Cli/commit/fb7e4bac76f019ca21f9fa298b618afc18fef474))
* Separate the alternatives of a nested Args.oneOf in help (#37) ([8a00e3c](https://github.com/easybuild-org/EasyBuild.Cli/commit/8a00e3c1f94b2a40a52e7bdb47db85c52c1d8133))
* Run the command named after an option when there is a default command (#36) ([784dab3](https://github.com/easybuild-org/EasyBuild.Cli/commit/784dab37f41272012c356b237634fe3626d1fb77))
* Complete paths on bash 3.2 (#34) ([b1286f7](https://github.com/easybuild-org/EasyBuild.Cli/commit/b1286f75857fdb55018ac09d798e2842dc515844))
* Ignore the completer of a list item that has choices (#41) ([f04ad70](https://github.com/easybuild-org/EasyBuild.Cli/commit/f04ad705a405886ce1e776653cf592b67b0eb646))
* Drop completion candidates with control characters (#42) ([6d2ca07](https://github.com/easybuild-org/EasyBuild.Cli/commit/6d2ca07c8d2c556a6935c99ad5d189e097cd95aa))
* Treat an option before a built-in command like any other command (#43) ([79ecfb8](https://github.com/easybuild-org/EasyBuild.Cli/commit/79ecfb8c11c87ebd7f026933987606023f1e0bd9))
* Complete paths when the completer of a file value finds nothing (#44) ([de49574](https://github.com/easybuild-org/EasyBuild.Cli/commit/de49574bfb91aed34907c99b5baefb2bbe0ebf92))
* Read option tokens the same way in the parser and completion (#45) ([8b0c735](https://github.com/easybuild-org/EasyBuild.Cli/commit/8b0c73544ef8ef60a2945c54d5688cb1b05cc3cc))

<strong><small>[View changes on Github](https://github.com/easybuild-org/EasyBuild.Cli/compare/5ba83ceb50db60e1f7c4a11732ce0225b75ec2d9..51303a90cdcf53531bb2ecac52b6b064dfc77ddb)</small></strong>

## 0.2.1 - 2026-12-09

### 🐞 Bug Fixes

* Parse args blocks of 6 or more values under Native AOT ([5ba83ce](https://github.com/easybuild-org/EasyBuild.Cli/commit/5ba83ceb50db60e1f7c4a11732ce0225b75ec2d9))

<strong><small>[View changes on Github](https://github.com/easybuild-org/EasyBuild.Cli/compare/ff5dabfb3d65bda70e82399ec2780e3ac0ca5f54..5ba83ceb50db60e1f7c4a11732ce0225b75ec2d9)</small></strong>

## 0.2.0 - 2026-12-09

### 🚀 Features

* Let an option take an implicit value (#2) ([ff5dabf](https://github.com/easybuild-org/EasyBuild.Cli/commit/ff5dabfb3d65bda70e82399ec2780e3ac0ca5f54))

<strong><small>[View changes on Github](https://github.com/easybuild-org/EasyBuild.Cli/compare/82440d000fe188042b017e083de677309b5d8a20..ff5dabfb3d65bda70e82399ec2780e3ac0ca5f54)</small></strong>

## 0.1.0 - 2026-12-09

### 🚀 Features

* Add EasyBuild.Cli ([e0f3eb5](https://github.com/easybuild-org/EasyBuild.Cli/commit/e0f3eb506e99fb300d31eb225eb0dd6f31a1465d))

### 🐞 Bug Fixes

* Keep the lock files independent of the SDK version ([91a6077](https://github.com/easybuild-org/EasyBuild.Cli/commit/91a6077ada9b5951b7282cecdcd7605d18af7a09))
* Compile the number values with Fable on Windows ([ebf3039](https://github.com/easybuild-org/EasyBuild.Cli/commit/ebf30395945d44b8ff18c7c92991ddc6ce65e34a))

## 0.0.0
