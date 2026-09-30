# Python 3.9+; preserves native result code. Example: .\run.ps1 edit --unity 'C:\...\Unity.exe' --out 'C:\QA\edit-01'
python "$PSScriptRoot/verify.py" @args
exit $LASTEXITCODE
