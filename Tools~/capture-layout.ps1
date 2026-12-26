<#
.SYNOPSIS
    Captures browser layout rectangles for every conformance page.
.DESCRIPTION
    For each page an instrumented copy is written beside the page. The copy
    appends a script that waits for document.fonts.ready, measures every
    element with an id (getBoundingClientRect rounded to 3 decimals plus the
    computed colour and font size), measures text lines for elements marked
    data-lines, and stores the result as JSON text in a <pre id="capture">.
    The browser is then run headless with --dump-dom; the JSON is read back
    from the dumped DOM and written beside the page as <name>.json.

    A page fails when the font "20px Test" is not loaded or when the layout
    viewport is not exactly 1280x720. When a headless window does not give
    exactly that viewport for the page itself, the capture is retried inside
    an iframe of exactly 1280x720 sitting in a larger window. A failed page
    writes no JSON (a stale JSON from an earlier run is removed) and the
    script exits 1 after processing every page.

    Pages are captured one browser at a time, so never more than the allowed
    four browsers run at once. Each browser run has a 30 s timeout; only the
    process started for that page is ended.
.EXAMPLE
    .\capture-layout.ps1
    .\capture-layout.ps1 -Browser "C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe" -Filter flex
#>
[CmdletBinding()]
param(
    [string]$Browser,
    [string]$Filter
)

$ErrorActionPreference = 'Stop'
$utf8NoBom = [System.Text.UTF8Encoding]::new($false)

function Find-Browser {
    $candidates = @(
        (Join-Path $env:ProgramFiles 'Microsoft\Edge\Application\msedge.exe'),
        (Join-Path ${env:ProgramFiles(x86)} 'Microsoft\Edge\Application\msedge.exe'),
        (Join-Path $env:LOCALAPPDATA 'Microsoft\Edge\Application\msedge.exe'),
        (Join-Path $env:ProgramFiles 'Google\Chrome\Application\chrome.exe'),
        (Join-Path ${env:ProgramFiles(x86)} 'Google\Chrome\Application\chrome.exe'),
        (Join-Path $env:LOCALAPPDATA 'Google\Chrome\Application\chrome.exe')
    )
    foreach ($candidate in $candidates) {
        if ($candidate -and (Test-Path -LiteralPath $candidate)) { return $candidate }
    }
    throw 'No Edge or Chrome executable found in the usual install paths; pass -Browser.'
}

# Injected into every page copy. Measures first, appends the <pre> last, so
# the capture element itself never shifts the rectangles it reports.
$measureScript = @'
<script>
(function () {
  var done = false;
  function r3(v) { return Math.round(v * 1000) / 1000; }
  function put(text) {
    var pre = document.createElement('pre');
    pre.id = 'capture';
    pre.textContent = text;
    document.body.appendChild(pre);
  }
  function measure() {
    if (done) { return; }
    done = true;
    var data = {
      viewport: [window.innerWidth, window.innerHeight],
      browser: navigator.userAgent,
      elements: {},
      lines: {}
    };
    var fontOk = false;
    try { fontOk = document.fonts.check('20px Test'); } catch (e) { fontOk = false; }
    if (!fontOk) {
      put(JSON.stringify({ error: 'font-not-loaded', viewport: data.viewport }));
      return;
    }
    var els = document.querySelectorAll('[id]');
    for (var i = 0; i < els.length; i++) {
      var el = els[i];
      if (el.id === 'capture') { continue; }
      var r = el.getBoundingClientRect();
      var cs = window.getComputedStyle(el);
      data.elements[el.id] = {
        x: r3(r.left), y: r3(r.top), w: r3(r.width), h: r3(r.height),
        color: cs.color, fontSize: parseFloat(cs.fontSize)
      };
    }
    var marked = document.querySelectorAll('[data-lines]');
    for (var j = 0; j < marked.length; j++) {
      var host = marked[j];
      var lines = [];
      var walker = document.createTreeWalker(host, NodeFilter.SHOW_TEXT, null);
      var node;
      while ((node = walker.nextNode())) {
        var text = node.nodeValue;
        if (!text) { continue; }
        var full = document.createRange();
        full.selectNodeContents(node);
        var allRects = full.getClientRects();
        var lineRects = [];
        for (var k = 0; k < allRects.length; k++) {
          if (allRects[k].width > 0 || allRects[k].height > 0) { lineRects.push(allRects[k]); }
        }
        if (!lineRects.length) { continue; }
        var texts = [];
        for (var m = 0; m < lineRects.length; m++) { texts.push(''); }
        for (var c = 0; c < text.length; c++) {
          var cr = document.createRange();
          cr.setStart(node, c);
          cr.setEnd(node, c + 1);
          var crs = cr.getClientRects();
          if (!crs.length) { continue; }
          var rr = crs[0];
          if (rr.width === 0 && rr.height === 0) { continue; }
          var best = -1;
          for (var q = 0; q < lineRects.length; q++) {
            var lr = lineRects[q];
            if (rr.top >= lr.top - 1 && rr.bottom <= lr.bottom + 1) { best = q; break; }
          }
          if (best < 0) {
            var bd = 1e9;
            for (var q2 = 0; q2 < lineRects.length; q2++) {
              var d = Math.abs(rr.top - lineRects[q2].top);
              if (d < bd) { bd = d; best = q2; }
            }
          }
          texts[best] += text.charAt(c);
        }
        for (var n = 0; n < lineRects.length; n++) {
          if (texts[n].trim() === '') { continue; }
          var lr3 = lineRects[n];
          lines.push({ x: r3(lr3.left), y: r3(lr3.top), w: r3(lr3.width), h: r3(lr3.height), text: texts[n] });
        }
      }
      data.lines[host.id] = lines;
    }
    put(JSON.stringify(data));
  }
  function arm() {
    // --dump-dom can snapshot before any text forces the font to load, so
    // request it explicitly; fonts.ready then waits for the real load.
    var waiting = null;
    try { waiting = document.fonts.load('20px Test'); } catch (e) { waiting = null; }
    if (waiting && waiting.then) {
      waiting.then(function () { measure(); }, function () { measure(); });
    } else if (document.fonts && document.fonts.ready) {
      document.fonts.ready.then(function () { measure(); });
    } else {
      measure();
    }
  }
  if (document.readyState === 'complete') { arm(); }
  else { window.addEventListener('load', arm); }
  setTimeout(function () { measure(); }, 2500);
})();
</script>
'@

$packageRoot = Split-Path -Parent $PSScriptRoot
$pagesRoot = Join-Path $packageRoot 'Tests~/Editor/Conformance/Pages~'
if (-not (Test-Path -LiteralPath $pagesRoot)) { throw "Pages folder not found: $pagesRoot" }
if (-not $Browser) { $Browser = Find-Browser }
if (-not (Test-Path -LiteralPath $Browser)) { throw "Browser not found: $Browser" }

$pages = @(Get-ChildItem -LiteralPath $pagesRoot -Recurse -File -Filter '*.html' |
    Where-Object { $_.Name -notlike '*.capture.html' -and $_.Name -notlike '*.capture-wrap.html' } |
    Sort-Object FullName)
if ($Filter) {
    $pages = @($pages | Where-Object { $_.FullName.Replace('\', '/') -like "*$Filter*" })
}
if ($pages.Count -eq 0) { throw 'No pages matched.' }

$passed = 0
$failed = @()

foreach ($page in $pages) {
    $jsonPath = [System.IO.Path]::ChangeExtension($page.FullName, '.json')
    $tmpCopy = Join-Path $page.DirectoryName ($page.BaseName + '.capture.html')
    $wrapCopy = Join-Path $page.DirectoryName ($page.BaseName + '.capture-wrap.html')
    $stamp = [Guid]::NewGuid().ToString('N')
    $userDir = Join-Path ([System.IO.Path]::GetTempPath()) ('htmlui-capture-' + $stamp)
    $proc = $null
    try {
        New-Item -ItemType Directory -Path $userDir | Out-Null
        $html = [System.IO.File]::ReadAllText($page.FullName)
        $bodyAt = $html.IndexOf('</body>')
        if ($bodyAt -lt 0) { throw 'page has no </body>' }
        $html = $html.Substring(0, $bodyAt) + $measureScript + "`n" + $html.Substring($bodyAt)
        [System.IO.File]::WriteAllText($tmpCopy, $html, $utf8NoBom)

        $target = $tmpCopy
        $windowSize = '1280,720'
        $jsonText = $null
        for ($attempt = 1; $attempt -le 2 -and $null -eq $jsonText; $attempt++) {
            $uri = ([System.Uri]$target).AbsoluteUri
            $argList = @(
                '--headless=new', '--disable-gpu', '--hide-scrollbars',
                '--force-device-scale-factor=1', '--allow-file-access-from-files',
                "--window-size=$windowSize", '--virtual-time-budget=3000',
                "--user-data-dir=$userDir", '--dump-dom', $uri
            )
            $psi = [System.Diagnostics.ProcessStartInfo]::new()
            $psi.FileName = $Browser
            $psi.UseShellExecute = $false
            $psi.CreateNoWindow = $true
            $psi.RedirectStandardOutput = $true
            $psi.RedirectStandardError = $true
            foreach ($a in $argList) { $psi.ArgumentList.Add($a) }
            $proc = [System.Diagnostics.Process]::Start($psi)
            $outTask = $proc.StandardOutput.ReadToEndAsync()
            $errTask = $proc.StandardError.ReadToEndAsync()
            if (-not $proc.WaitForExit(30000)) {
                try { $proc.Kill($true) } catch { }
                [void]$proc.WaitForExit(5000)
                throw 'browser timed out after 30 s'
            }
            $stdout = $outTask.GetAwaiter().GetResult()
            $stderr = $errTask.GetAwaiter().GetResult()
            $match = [regex]::Match($stdout, '<pre id="capture">(.*?)</pre>', [System.Text.RegularExpressions.RegexOptions]::Singleline)
            if (-not $match.Success) {
                throw "no capture block in browser output ($stderr)"
            }
            $candidate = [System.Net.WebUtility]::HtmlDecode($match.Groups[1].Value)
            $data = $candidate | ConvertFrom-Json
            if ($data.error) { throw "capture reported: $($data.error)" }
            $vp = @($data.viewport)
            if ($vp.Count -eq 2 -and $vp[0] -eq 1280 -and $vp[1] -eq 720) {
                $jsonText = $candidate
            } elseif ($attempt -eq 1) {
                # The headless window is not exactly the requested size: retry
                # with the page inside an iframe of exactly 1280x720.
                $wrapScript = @'
<script>
window.addEventListener('load', function () {
  var frame = document.querySelector('iframe');
  var timer = setInterval(function () {
    try {
      var pre = frame.contentDocument.getElementById('capture');
      if (pre) {
        clearInterval(timer);
        var copy = document.createElement('pre');
        copy.id = 'capture';
        copy.textContent = pre.textContent;
        document.body.appendChild(copy);
      }
    } catch (e) { }
  }, 50);
});
</script>
'@
                $iframeName = Split-Path -Leaf $tmpCopy
                $wrap = "<!DOCTYPE html>`n<html>`n<head><meta charset=`"utf-8`"><style>html,body{margin:0}iframe{display:block;border:0;width:1280px;height:720px}</style></head>`n<body>`n<iframe src=`"$iframeName`"></iframe>`n$wrapScript`n</body>`n</html>`n"
                [System.IO.File]::WriteAllText($wrapCopy, $wrap, $utf8NoBom)
                $target = $wrapCopy
                $windowSize = '1400,860'
            } else {
                throw "viewport $($vp -join 'x') is not 1280x720"
            }
            if ($proc) { try { $proc.Dispose() } catch { }; $proc = $null }
        }
        if ($null -eq $jsonText) { throw 'no capture produced' }
        [System.IO.File]::WriteAllText($jsonPath, $jsonText, $utf8NoBom)
        $passed++
        Write-Host "ok    $($page.Name)"
    } catch {
        $failed += "$($page.FullName): $($_.Exception.Message)"
        if (Test-Path -LiteralPath $jsonPath) { Remove-Item -LiteralPath $jsonPath -Force -ErrorAction SilentlyContinue }
        Write-Host "FAIL  $($page.Name): $($_.Exception.Message)"
    } finally {
        if ($proc) { try { $proc.Dispose() } catch { } }
        foreach ($leftover in @($tmpCopy, $wrapCopy)) {
            if ($leftover -and (Test-Path -LiteralPath $leftover)) { Remove-Item -LiteralPath $leftover -Force -ErrorAction SilentlyContinue }
        }
        if (Test-Path -LiteralPath $userDir) {
            for ($try = 0; $try -lt 10 -and (Test-Path -LiteralPath $userDir); $try++) {
                Remove-Item -LiteralPath $userDir -Recurse -Force -ErrorAction SilentlyContinue
                if (Test-Path -LiteralPath $userDir) { Start-Sleep -Milliseconds 100 }
            }
        }
    }
}

Write-Host "passed $passed of $($pages.Count) pages"
if ($failed.Count -gt 0) {
    $failed | ForEach-Object { Write-Host "FAILED $_" }
    exit 1
}
