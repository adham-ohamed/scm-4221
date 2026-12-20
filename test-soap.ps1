$ErrorActionPreference = "Stop"

$soap = @"
<s:Envelope xmlns:s="http://schemas.xmlsoap.org/soap/envelope/">
  <s:Body>
    <GetAvailableUnits xmlns="http://tempuri.org/">
      <resourceId>4221-R1</resourceId>
    </GetAvailableUnits>
  </s:Body>
</s:Envelope>
"@

$params = @{
    Uri = "http://localhost:5101/Availability.svc"
    Method = "Post"
    ContentType = "text/xml; charset=utf-8"
    Headers = @{ SOAPAction = '"http://tempuri.org/IAvailabilitySoap/GetAvailableUnits"' }
    UseBasicParsing = $true
}

$response = Invoke-WebRequest @params -Body $soap
Write-Output "PASS: SOAP response"
Write-Output $response.Content

try {
    Invoke-WebRequest @params -Body ($soap.Replace("4221-R1", "INVALID")) | Out-Null
    throw "Expected SOAP Fault but request succeeded."
}
catch {
    if ($_.Exception.Response -and [int]$_.Exception.Response.StatusCode -eq 500) {
        Write-Output "PASS: Invalid resource returned HTTP 500"
        Write-Output $_.ErrorDetails.Message
    }
    else {
        throw
    }
}
