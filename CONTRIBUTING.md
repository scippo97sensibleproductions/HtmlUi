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

If your change adds a cache or skips work, also add the test described in [Testing caches and skipped work](Documentation~/architecture.md#testing-caches-and-skipped-work).

To learn how the package is built, read the [architecture document](Documentation~/architecture.md).
