# TASK-280: a published module zip must not name the build machine's folders. Dot-source it; Get-ZipMachinePathProblem
# reads the metadata exactly, where the pack-time scan (RADKIT011) can only search text: the PDB path in each DLL the
# zip ships a PDB for (one built with the module), and every portable PDB's document names (stored split into parts,
# so no text search finds them), must be mapped (/_/..., or /_1/... for a NuGet root), as deterministic source paths
# make them. Returns one line per problem; none means the zip is clean.

function Get-ZipMachinePathProblem([string]$Zip) {
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $mapped = '^/_\d*/'
    $archive = [IO.Compression.ZipFile]::OpenRead($Zip)
    try {
        $pdbs = @($archive.Entries | Where-Object FullName -like '*.pdb' | ForEach-Object { $_.FullName -replace '\.pdb$' })
        foreach ($entry in $archive.Entries | Where-Object { $_.FullName -match '\.(dll|pdb)$' }) {
            $isDll = $entry.FullName -like '*.dll'
            if ($isDll -and ($entry.FullName -replace '\.dll$') -notin $pdbs) { continue }   # a third-party DLL
            $buffer = [IO.MemoryStream]::new()
            $stream = $entry.Open(); try { $stream.CopyTo($buffer) } finally { $stream.Dispose() }
            $buffer.Position = 0
            if ($isDll) {
                $pe = [System.Reflection.PortableExecutable.PEReader]::new($buffer)
                try {
                    foreach ($debug in $pe.ReadDebugDirectory() | Where-Object Type -eq ([System.Reflection.PortableExecutable.DebugDirectoryEntryType]::CodeView)) {
                        $path = $pe.ReadCodeViewDebugDirectoryData($debug).Path
                        if ($path -notmatch $mapped) { "$($entry.FullName) names its PDB at $path" }
                    }
                } finally { $pe.Dispose() }
            } else {
                $provider = [System.Reflection.Metadata.MetadataReaderProvider]::FromPortablePdbStream($buffer)
                try {
                    $md = $provider.GetMetadataReader()
                    foreach ($handle in $md.Documents) {
                        $name = $md.GetString($md.GetDocument($handle).Name)
                        if ($name -notmatch $mapped) { "$($entry.FullName) holds the source path $name" }
                    }
                } catch [System.BadImageFormatException] { }   # a Windows (MSF) PDB: not readable here
                finally { $provider.Dispose() }
            }
        }
    } finally { $archive.Dispose() }
}
