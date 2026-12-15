<#
.SYNOPSIS
    TASK-354: fails an in-Revit run whose TRX doesn't report each test exactly once.
.DESCRIPTION
    On Revit 2025, ricaun.RevitTest sometimes reports copies of one result (the same testId and duration) in place of
    others: 65 results, 52 distinct tests, the rest with no result at all. The counters count the copies, so a failing
    test can vanish from a run that says "65 passed". This check fails such a report, naming the tests listed more than
    once, and, given the expected tests, names those with no result. A report with no result at all fails too, quoting
    the TRX's run warnings: the adapter's console can die before discovery and vstest still exit 0 (upstream #90).

    The expected tests are -ExpectedTests (full names, comma-separated) or -TestAssembly: the [Test] methods of the
    built test assembly, read from its metadata (System.Reflection.Metadata), never loaded, so RevitAPI isn't needed.
    Exit code 0 = every test reported once, 1 = not.
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$TrxPath,
    [string[]]$ExpectedTests,
    [string]$TestAssembly
)
$ErrorActionPreference = 'Stop'

function Get-NUnitTestName([string]$Path) {
    $stream = [IO.File]::OpenRead($Path)
    $pe = [System.Reflection.PortableExecutable.PEReader]::new($stream)
    try {
        $md = [System.Reflection.Metadata.PEReaderExtensions]::GetMetadataReader($pe)
        foreach ($typeHandle in $md.TypeDefinitions) {
            $type = $md.GetTypeDefinition($typeHandle)
            $className = $md.GetString($type.Name)
            $outer = $type
            while (-not $outer.GetDeclaringType().IsNil) {
                $outer = $md.GetTypeDefinition($outer.GetDeclaringType())
                $className = "$($md.GetString($outer.Name))+$className"
            }
            $namespace = $md.GetString($outer.Namespace)
            if ($namespace) { $className = "$namespace.$className" }
            foreach ($methodHandle in $type.GetMethods()) {
                $method = $md.GetMethodDefinition($methodHandle)
                foreach ($attributeHandle in $method.GetCustomAttributes()) {
                    $constructor = $md.GetCustomAttribute($attributeHandle).Constructor
                    if ($constructor.Kind -ne [System.Reflection.Metadata.HandleKind]::MemberReference) { continue }
                    $parent = $md.GetMemberReference([System.Reflection.Metadata.MemberReferenceHandle]$constructor).Parent
                    if ($parent.Kind -ne [System.Reflection.Metadata.HandleKind]::TypeReference) { continue }
                    $attributeType = $md.GetTypeReference([System.Reflection.Metadata.TypeReferenceHandle]$parent)
                    if ($md.GetString($attributeType.Namespace) -eq 'NUnit.Framework' -and $md.GetString($attributeType.Name) -eq 'TestAttribute') {
                        "$className.$($md.GetString($method.Name))"
                    }
                }
            }
        }
    }
    finally { $pe.Dispose(); $stream.Dispose() }
}

if (-not (Test-Path -LiteralPath $TrxPath)) {
    Write-Host "In-Revit report: No TRX at '$TrxPath'."
    exit 1
}
if ($TestAssembly -and -not (Test-Path -LiteralPath $TestAssembly)) {
    Write-Host "In-Revit report: No test assembly at '$TestAssembly': build the in-Revit test project first."
    exit 1
}

[xml]$doc = Get-Content -LiteralPath $TrxPath -Raw
$ns = @{ t = 'http://microsoft.com/schemas/VisualStudio/TeamTest/2010' }
$classOf = @{}
foreach ($test in @(Select-Xml -Xml $doc -XPath '//t:TestDefinitions/t:UnitTest' -Namespace $ns | ForEach-Object Node)) {
    $method = $test.GetElementsByTagName('TestMethod') | Select-Object -First 1
    if ($method) { $classOf[$test.id] = "$($method.className).$($method.name)" }
}
$results = @(Select-Xml -Xml $doc -XPath '//t:Results/t:UnitTestResult' -Namespace $ns | ForEach-Object Node)
$reported = @($results | ForEach-Object { if ($classOf.ContainsKey($_.testId)) { $classOf[$_.testId] } else { $_.testName } })
$distinct = @($reported | Sort-Object -Unique)

if ($results.Count -eq 0) {
    # The adapter's console died before discovery (ricaun.RevitTest#90), and vstest can still exit 0: say why.
    $why = @(Select-Xml -Xml $doc -XPath '//t:RunInfos/t:RunInfo/t:Text' -Namespace $ns | ForEach-Object { $_.Node.InnerText.Trim() })
    Write-Host "In-Revit report: the TRX holds no result at all. $($why -join ' ')"
    exit 1
}

$failed = $false
if ($reported.Count -ne $distinct.Count) {
    $failed = $true
    $copies = ($reported | Group-Object | Where-Object Count -gt 1 | ForEach-Object { "$($_.Name) x$($_.Count)" }) -join ', '
    Write-Host ("In-Revit report garbled (TASK-354): $($reported.Count) results but only $($distinct.Count) distinct tests. " +
        "Listed more than once: $copies. Its counters count the copies, so they are not this run's result: run it again.")
}

if ($TestAssembly) { $ExpectedTests = @(Get-NUnitTestName $TestAssembly) }
$ExpectedTests = @($ExpectedTests | ForEach-Object { $_ -split ',' } | ForEach-Object Trim | Where-Object { $_ })
if ($ExpectedTests.Count -gt 0) {
    $missing = @($ExpectedTests | Where-Object { $_ -notin $distinct } | Sort-Object)
    if ($missing.Count -gt 0) {
        $failed = $true
        Write-Host "In-Revit report: $($missing.Count) expected test(s) have no result: $($missing -join ', ')"
    }
}

if ($failed) { exit 1 }
$against = if ($ExpectedTests.Count -gt 0) { ", every one of $($ExpectedTests.Count) expected tests reported" } else { '' }
Write-Host "In-Revit report OK: $($reported.Count) results, $($distinct.Count) distinct tests$against."
exit 0
