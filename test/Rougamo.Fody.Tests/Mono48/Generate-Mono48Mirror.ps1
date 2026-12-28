param(
    [string]$ProjectRoot = $(Split-Path -Parent $PSScriptRoot),
    [string]$Configuration = "Debug",
    [string]$DefineConstants = ""
)

$ErrorActionPreference = "Stop"

$items = @(
    @{ Namespace = "Rougamo.Fody.Tests.Mono48"; Class = "MonoTests"; TargetType = "Rougamo.Fody.Tests.MonoTests"; SourceFile = "MonoTests.cs" },
    @{ Namespace = "Rougamo.Fody.Tests.Mono48"; Class = "BasicTest"; TargetType = "Rougamo.Fody.Tests.BasicTest"; SourceFile = "BasicTest.cs" },
    @{ Namespace = "Rougamo.Fody.Tests.Mono48"; Class = "IssueTest"; TargetType = "Rougamo.Fody.Tests.IssueTest"; SourceFile = "IssueTest.cs" },
    @{ Namespace = "Rougamo.Fody.Tests.Mono48"; Class = "ConfiguredMoTests"; TargetType = "Rougamo.Fody.Tests.ConfiguredMoTests"; SourceFile = "ConfiguredMoTests.cs" },
    @{ Namespace = "Rougamo.Fody.Tests.Mono48"; Class = "PatternTests"; TargetType = "Rougamo.Fody.Tests.PatternTests"; SourceFile = "PatternTests.cs" },

    @{ Namespace = "Rougamo.Fody.Tests.Mono48.Signatures"; Class = "SignatureBasicTests"; TargetType = "Rougamo.Fody.Tests.Signatures.SignatureBasicTests"; SourceFile = "Signatures/SignatureBasicTests.cs" },
    @{ Namespace = "Rougamo.Fody.Tests.Mono48.Signatures"; Class = "WildcardMatchTests"; TargetType = "Rougamo.Fody.Tests.Signatures.WildcardMatchTests"; SourceFile = "Signatures/WildcardMatchTests.cs" },
    @{ Namespace = "Rougamo.Fody.Tests.Mono48.Signatures"; Class = "PropertyMatchTests"; TargetType = "Rougamo.Fody.Tests.Signatures.PropertyMatchTests"; SourceFile = "Signatures/PropertyMatchTests.cs" },
    @{ Namespace = "Rougamo.Fody.Tests.Mono48.Signatures"; Class = "GetterMatchTests"; TargetType = "Rougamo.Fody.Tests.Signatures.GetterMatchTests"; SourceFile = "Signatures/PropertyMatchTests.cs" },
    @{ Namespace = "Rougamo.Fody.Tests.Mono48.Signatures"; Class = "SetterMatchTests"; TargetType = "Rougamo.Fody.Tests.Signatures.SetterMatchTests"; SourceFile = "Signatures/PropertyMatchTests.cs" },
    @{ Namespace = "Rougamo.Fody.Tests.Mono48.Signatures"; Class = "PatternParseTests"; TargetType = "Rougamo.Fody.Tests.Signatures.PatternParseTests"; SourceFile = "Signatures/PatternParseTests.cs" },
    @{ Namespace = "Rougamo.Fody.Tests.Mono48.Signatures"; Class = "ExecutionMatchTests"; TargetType = "Rougamo.Fody.Tests.Signatures.ExecutionMatchTests"; SourceFile = "Signatures/ExecutionMatchTests.cs" },
    @{ Namespace = "Rougamo.Fody.Tests.Mono48.Signatures"; Class = "MethodMatchTests"; TargetType = "Rougamo.Fody.Tests.Signatures.MethodMatchTests"; SourceFile = "Signatures/ExecutionMatchTests.cs" }
)

function New-DefinedSymbols {
    param(
        [bool]$IsDebug,
        [string]$ExtraConstants
    )

    $symbols = New-Object 'System.Collections.Generic.HashSet[string]' ([System.StringComparer]::Ordinal)
    $defaultSymbols = @(
        "NETFRAMEWORK",
        "NET48",
        "NET48_OR_GREATER",
        "NET472_OR_GREATER",
        "NET471_OR_GREATER",
        "NET47_OR_GREATER",
        "NET462_OR_GREATER",
        "NET461_OR_GREATER",
        "NET46_OR_GREATER",
        "NET452_OR_GREATER",
        "NET451_OR_GREATER",
        "NET45_OR_GREATER",
        "NET40_OR_GREATER",
        "NET35_OR_GREATER",
        "NET20_OR_GREATER",
        "MONO_COMPAT",
        "TRACE"
    )
    foreach ($sym in $defaultSymbols) {
        [void]$symbols.Add($sym)
    }

    if ($IsDebug) {
        [void]$symbols.Add("DEBUG")
    }
    else {
        [void]$symbols.Add("RELEASE")
    }

    if (-not [string]::IsNullOrWhiteSpace($ExtraConstants)) {
        foreach ($sym in ($ExtraConstants -split '[;,\s]+')) {
            if (-not [string]::IsNullOrWhiteSpace($sym)) {
                [void]$symbols.Add($sym.Trim())
            }
        }
    }

    return ,$symbols
}

function Parse-UnaryExpr {
    param($State)

    if ($State.Pos -ge $State.Tokens.Count) {
        return $false
    }

    $token = $State.Tokens[$State.Pos]
    if ($token -ceq '!') {
        $State.Pos++
        return -not (Parse-UnaryExpr -State $State)
    }

    if ($token -ceq '(') {
        $State.Pos++
        $val = Parse-OrExpr -State $State
        if ($State.Pos -lt $State.Tokens.Count -and $State.Tokens[$State.Pos] -ceq ')') {
            $State.Pos++
        }
        return [bool]$val
    }

    $State.Pos++
    if ($token -ceq 'true') {
        return $true
    }
    if ($token -ceq 'false') {
        return $false
    }

    return [bool]$State.Symbols.Contains($token)
}

function Parse-EqExpr {
    param($State)

    $left = [bool](Parse-UnaryExpr -State $State)
    while ($State.Pos -lt $State.Tokens.Count) {
        $op = $State.Tokens[$State.Pos]
        if ($op -ceq '==' -or $op -ceq '!=') {
            $State.Pos++
            $right = [bool](Parse-UnaryExpr -State $State)
            if ($op -ceq '==') {
                $left = ($left -eq $right)
            }
            else {
                $left = ($left -ne $right)
            }
        }
        else {
            break
        }
    }
    return [bool]$left
}

function Parse-AndExpr {
    param($State)

    $left = [bool](Parse-EqExpr -State $State)
    while ($State.Pos -lt $State.Tokens.Count -and $State.Tokens[$State.Pos] -ceq '&&') {
        $State.Pos++
        $right = [bool](Parse-EqExpr -State $State)
        $left = ($left -and $right)
    }
    return [bool]$left
}

function Parse-OrExpr {
    param($State)

    $left = [bool](Parse-AndExpr -State $State)
    while ($State.Pos -lt $State.Tokens.Count -and $State.Tokens[$State.Pos] -ceq '||') {
        $State.Pos++
        $right = [bool](Parse-AndExpr -State $State)
        $left = ($left -or $right)
    }
    return [bool]$left
}

function Test-PreprocessorCondition {
    param(
        [string]$Expression,
        [System.Collections.Generic.HashSet[string]]$DefinedSymbols
    )

    $cleaned = [regex]::Replace($Expression, '/\*[\s\S]*?\*/', '')
    $cleaned = [regex]::Replace($cleaned, '//.*$', '')
    $tokenMatches = [regex]::Matches($cleaned, '\(|\)|&&|\|\||==|!=|!|[A-Za-z_][A-Za-z0-9_]*')
    $tokens = New-Object System.Collections.Generic.List[string]
    foreach ($m in $tokenMatches) {
        [void]$tokens.Add($m.Value)
    }

    if ($tokens.Count -eq 0) {
        return $false
    }

    $state = [pscustomobject]@{
        Tokens  = $tokens
        Pos     = 0
        Symbols = $DefinedSymbols
    }

    return [bool](Parse-OrExpr -State $state)
}

function Get-ActiveContent {
    param(
        [string]$Content,
        [System.Collections.Generic.HashSet[string]]$DefinedSymbols
    )

    $lines = $Content -split "`r?`n"
    $frames = New-Object System.Collections.Generic.List[object]
    [void]$frames.Add([pscustomobject]@{
        ParentActive  = $true
        BranchTaken   = $true
        CurrentActive = $true
    })
    $sb = New-Object System.Text.StringBuilder

    foreach ($line in $lines) {
        if ($line -match '^\s*#if\s+(.+)$') {
            $parent = [bool]$frames[$frames.Count - 1].CurrentActive
            $condition = [bool](Test-PreprocessorCondition -Expression $matches[1] -DefinedSymbols $DefinedSymbols)
            $active = ($parent -and $condition)
            [void]$frames.Add([pscustomobject]@{
                ParentActive  = $parent
                BranchTaken   = $condition
                CurrentActive = $active
            })
            continue
        }

        if ($line -match '^\s*#elif\s+(.+)$') {
            if ($frames.Count -gt 1) {
                $frame = $frames[$frames.Count - 1]
                if ($frame.BranchTaken) {
                    $frame.CurrentActive = $false
                }
                else {
                    $condition = [bool](Test-PreprocessorCondition -Expression $matches[1] -DefinedSymbols $DefinedSymbols)
                    $frame.BranchTaken = $condition
                    $frame.CurrentActive = ($frame.ParentActive -and $condition)
                }
            }
            continue
        }

        if ($line -match '^\s*#else\b') {
            if ($frames.Count -gt 1) {
                $frame = $frames[$frames.Count - 1]
                $frame.CurrentActive = ($frame.ParentActive -and (-not $frame.BranchTaken))
                $frame.BranchTaken = $true
            }
            continue
        }

        if ($line -match '^\s*#endif\b') {
            if ($frames.Count -gt 1) {
                [void]$frames.RemoveAt($frames.Count - 1)
            }
            continue
        }

        if ($frames[$frames.Count - 1].CurrentActive) {
            [void]$sb.AppendLine($line)
        }
    }

    return $sb.ToString()
}

$isDebug = $Configuration -imatch 'debug'
$definedSymbols = New-DefinedSymbols -IsDebug $isDebug -ExtraConstants $DefineConstants

$factPattern = '(?ms)\[Fact(?:\([^\)]*\))?\]\s*public\s+(?:async\s+)?(?:Task|void)\s+([A-Za-z_][A-Za-z0-9_]*)\s*\('
$grouped = [ordered]@{}

foreach ($item in $items) {
    $sourcePath = Join-Path $ProjectRoot $item.SourceFile
    $content = Get-Content -Path $sourcePath -Raw -Encoding UTF8
    $content = Get-ActiveContent -Content $content -DefinedSymbols $definedSymbols
    $names = [regex]::Matches($content, $factPattern) | ForEach-Object { $_.Groups[1].Value } | Select-Object -Unique

    if (-not $grouped.Contains($item.Namespace)) {
        $grouped[$item.Namespace] = @()
    }
    $grouped[$item.Namespace] += [pscustomobject]@{
        Class = $item.Class
        TargetType = $item.TargetType
        Methods = $names
    }
}

$sb = New-Object System.Text.StringBuilder
[void]$sb.AppendLine("#if NET48 && MONO_COMPAT")
[void]$sb.AppendLine("using Xunit;")
[void]$sb.AppendLine("")
[void]$sb.AppendLine("// <auto-generated>")
[void]$sb.AppendLine("// Generated by Mono48/Generate-Mono48Mirror.ps1")
[void]$sb.AppendLine("// </auto-generated>")
[void]$sb.AppendLine("")

foreach ($ns in $grouped.Keys) {
    [void]$sb.AppendLine("namespace $ns")
    [void]$sb.AppendLine("{")
    foreach ($entry in $grouped[$ns]) {
        [void]$sb.AppendLine("    [Collection(""Mono48"")]")
        [void]$sb.AppendLine("    public class $($entry.Class)")
        [void]$sb.AppendLine("    {")
        foreach ($method in $entry.Methods) {
            $factFullName = "$($entry.TargetType).$method"
            [void]$sb.AppendLine("        [Fact] public void $method() => MonoRunnerBridge.RunMonoFact(""$factFullName"");")
        }
        [void]$sb.AppendLine("    }")
        [void]$sb.AppendLine("")
    }
    [void]$sb.AppendLine("}")
    [void]$sb.AppendLine("")
}

[void]$sb.AppendLine("#endif")

$outputPath = Join-Path $PSScriptRoot "Mono48MirrorTests.g.cs"
[System.IO.File]::WriteAllText($outputPath, $sb.ToString(), (New-Object System.Text.UTF8Encoding($false)))
Write-Host "Generated $outputPath"
