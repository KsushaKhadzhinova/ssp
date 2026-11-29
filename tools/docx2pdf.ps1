param([string]$Path)
# Открывает docx в Word, обновляет оглавление, сохраняет docx и экспортирует PDF; закрывает Word
$word = New-Object -ComObject Word.Application
$word.Visible = $false
try {
  $doc = $word.Documents.Open($Path)
  $doc.TablesOfContents | ForEach-Object { $_.Update() }
  $doc.Fields.Update() | Out-Null
  $doc.Save()
  $pdf = [System.IO.Path]::ChangeExtension($Path, ".pdf")
  $doc.ExportAsFixedFormat($pdf, 17)
  $doc.Close($false)
} finally {
  $word.Quit()
  [System.Runtime.InteropServices.Marshal]::ReleaseComObject($word) | Out-Null
}
