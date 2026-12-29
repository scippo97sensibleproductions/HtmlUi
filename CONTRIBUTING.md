# Contributing to HtmlUi

This page is for people who want to report a problem or change HtmlUi. Issues and pull requests are welcome.

## Terms for contributions

HtmlUi is offered under the [HtmlUi Community License](LICENSE.md). Companies above the revenue limit can get a separate license. To keep
both possible, by sending a contribution you:

- confirm that you wrote it, or have the right to give it under these terms; and
- give Scippo97 Sensible Productions a perpetual, worldwide, royalty-free, irrevocable right to use, change, distribute and license it,
  under the HtmlUi Community License or any other terms.

You keep the copyright in your contribution.

## Before you send a change

Run the tests from the repository folder. You need the .NET 10 SDK:

```powershell
.\Tools~\test.ps1
```

Some changes need more:

- **A cache, or work that is skipped:** add the test described in [Testing caches and skipped work](Documentation~/architecture.md#testing-caches-and-skipped-work).
- **A CSS property:** follow [Add a CSS property](Documentation~/architecture.md#add-a-css-property), and write the CSS reference again with
  `.\Tools~\htmlui.ps1 reference -o Documentation~/css-reference.md`.
- **A new message:** add its code to [section 9 of the guide](Documentation~/guide.md#9-fix-messages-by-code). A test fails without it.
- **Anything a user of the package notices:** add a line to the [changelog](CHANGELOG.md), and change the [guide](Documentation~/guide.md).
- **`Runtime/Unity`:** run `GpuMatchesRasterTests` in the Unity Test Runner. The command above cannot run it.

The [architecture document](Documentation~/architecture.md) describes how the package is built and where a change belongs.
