param(
	[Parameter(Mandatory = $true)]
	[string]$SourcePng,
	[Parameter(Mandatory = $true)]
	[string]$OutputIco
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$iconSizes = @(16, 20, 24, 32, 40, 48, 64, 128, 256)
$sourceImage = [System.Drawing.Image]::FromFile($SourcePng)
$iconFrames = New-Object System.Collections.Generic.List[object]

try
{
	foreach($iconSize in $iconSizes)
	{
		$bitmap = New-Object System.Drawing.Bitmap($iconSize, $iconSize, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
		$graphics = [System.Drawing.Graphics]::FromImage($bitmap)
		try
		{
			$graphics.Clear([System.Drawing.Color]::Transparent)
			$graphics.CompositingMode = [System.Drawing.Drawing2D.CompositingMode]::SourceCopy
			$graphics.CompositingQuality = [System.Drawing.Drawing2D.CompositingQuality]::HighQuality
			$graphics.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
			$graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
			$graphics.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
			$graphics.DrawImage($sourceImage, 0, 0, $iconSize, $iconSize)
		}
		finally
		{
			$graphics.Dispose()
		}

		$memory = New-Object System.IO.MemoryStream
		try
		{
			$bitmap.Save($memory, [System.Drawing.Imaging.ImageFormat]::Png)
			$iconFrames.Add([pscustomobject]@{ Size = $iconSize; Bytes = $memory.ToArray() })
		}
		finally
		{
			$memory.Dispose()
			$bitmap.Dispose()
		}
	}
}
finally
{
	$sourceImage.Dispose()
}

$fileStream = [System.IO.File]::Create($OutputIco)
$writer = New-Object System.IO.BinaryWriter($fileStream)
try
{
	$writer.Write([uint16]0)
	$writer.Write([uint16]1)
	$writer.Write([uint16]$iconFrames.Count)
	$dataOffset = 6 + (16 * $iconFrames.Count)

	foreach($iconFrame in $iconFrames)
	{
		$dimension = if($iconFrame.Size -ge 256) { 0 } else { $iconFrame.Size }
		$writer.Write([byte]$dimension)
		$writer.Write([byte]$dimension)
		$writer.Write([byte]0)
		$writer.Write([byte]0)
		$writer.Write([uint16]1)
		$writer.Write([uint16]32)
		$writer.Write([uint32]$iconFrame.Bytes.Length)
		$writer.Write([uint32]$dataOffset)
		$dataOffset += $iconFrame.Bytes.Length
	}

	foreach($iconFrame in $iconFrames)
	{
		$writer.Write($iconFrame.Bytes)
	}
}
finally
{
	$writer.Dispose()
	$fileStream.Dispose()
}

Write-Output "Created $OutputIco with $($iconFrames.Count) sizes"
