---
last_commit_released: 438488bbd90f13456bb83404715e3bb9761f3436
name: EasyBuild.Cli
---

# Changelog

All notable changes to this project will be documented in this file.

This project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

This changelog is generated using [EasyBuild.ShipIt](https://github.com/easybuild-org/EasyBuild.ShipIt).

⚠ Only edit the front matter metadata at the top of this file. All other changes will be overwritten when a new release is created.

## 1.0.0 - 2026-12-12

### 🏗️ Breaking changes

* Move CliRuntime.colored to TextStyle.colored (#8) ([2f7328a](https://github.com/easybuild-org/EasyBuild.Cli/commit/2f7328a9ba13ff09715d3f03fde825c72d05ad9d))
* Represent completion shells with a Shell union (#10) ([a6c7e33](https://github.com/easybuild-org/EasyBuild.Cli/commit/a6c7e3387869f8f51bd33332d1810c7e019c89c2))
* Move the parser metadata types to EasyBuild.Cli.Advanced (#14) ([e3268a4](https://github.com/easybuild-org/EasyBuild.Cli/commit/e3268a4556af733d1e045d6bba594a6ef551941e))

### 🚀 Features

* Explain a bare Argument.create inside args { } (#7) ([8410975](https://github.com/easybuild-org/EasyBuild.Cli/commit/84109759b2b157b8f96f0572b61f33f4b490bd5e))
* Report a flag that defaults to true and cannot be turned off (#12) ([925fa71](https://github.com/easybuild-org/EasyBuild.Cli/commit/925fa71a25273148f55f33d7264c0534c00fbc94))
* Take the command line as a string seq in every entry point (#13) ([6309bcd](https://github.com/easybuild-org/EasyBuild.Cli/commit/6309bcdeb30c0bc6dd8d915f347734b36400288b))
* Suggest a close key and shorten long placeholders in Value.choice (#15) ([66a1230](https://github.com/easybuild-org/EasyBuild.Cli/commit/66a123052da1086e35a20f7be6a3e9eb1d91de92))
* Report more definition mistakes in Cli.verify (#17) ([1427a19](https://github.com/easybuild-org/EasyBuild.Cli/commit/1427a19fb34c73461200441d6514b79e5ccedba1))

### 🐞 Bug Fixes

* Show the Options section before the grouped sections in help (#11) ([92358e2](https://github.com/easybuild-org/EasyBuild.Cli/commit/92358e2357e8d08ab5f38caa68be5ab911854ca8))
* Stop -h from hiding unknown short options (#16) ([40046d2](https://github.com/easybuild-org/EasyBuild.Cli/commit/40046d2daec53de7c99fd2ad98d7bd23642492c1))
* Stop reporting a value option whose default is "on" (#19) ([438488b](https://github.com/easybuild-org/EasyBuild.Cli/commit/438488bbd90f13456bb83404715e3bb9761f3436))

<strong><small>[View changes on Github](https://github.com/easybuild-org/EasyBuild.Cli/compare/5ba83ceb50db60e1f7c4a11732ce0225b75ec2d9..438488bbd90f13456bb83404715e3bb9761f3436)</small></strong>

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
