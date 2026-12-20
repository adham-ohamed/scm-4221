function Get-AvailableUnits {
    $soap = @'
<s:Envelope xmlns:s="http://schemas.xmlsoap.org/soap/envelope/">
  <s:Body>
    <GetAvailableUnits xmlns="http://tempuri.org/">
      <resourceId>4221-R1</resourceId>
    </GetAvailableUnits>
  </s:Body>
</s:Envelope>
'@

    $response = Invoke-WebRequest `
        -Uri "http://localhost:5101/Availability.svc" `
        -Method Post `
        -ContentType "text/xml; charset=utf-8" `
        -Headers @{ SOAPAction = '"http://tempuri.org/IAvailabilitySoap/GetAvailableUnits"' } `
        -Body $soap `
        -UseBasicParsing

    [xml]$xml = $response.Content

    return [int]$xml.SelectSingleNode(
        "//*[local-name()='GetAvailableUnitsResult']"
    ).InnerText
}

$initial = Get-AvailableUnits
Write-Output "Initial capacity: $initial"

if ($initial -lt 4) {
    throw "Not enough available units to run this test."
}

$invalidBody = @{
    resourceId = "4221-R1"
    quantity = $initial - 1
} | ConvertTo-Json

$status = 0

try {
    Invoke-RestMethod `
        -Uri "http://localhost:5101/orders" `
        -Method Post `
        -ContentType "application/json" `
        -Body $invalidBody | Out-Null
} catch {
    $status = [int]$_.Exception.Response.StatusCode
}

if ($status -ne 409) {
    throw "Expected HTTP 409, received $status."
}

Write-Output "PASS: Retail minimum rule"

$afterRejection = Get-AvailableUnits

if ($afterRejection -ne $initial) {
    throw "Rejected order changed inventory."
}

Write-Output "PASS: Rejected order leaves inventory unchanged"

$body = @{
    resourceId = "4221-R1"
    quantity = 1
} | ConvertTo-Json

$order = Invoke-RestMethod `
    -Uri "http://localhost:5101/orders" `
    -Method Post `
    -ContentType "application/json" `
    -Body $body

try {
    $found = Invoke-RestMethod `
        -Uri "http://localhost:5101/orders/$($order.id)"

    if ($found.quantity -ne 1) {
        throw "Incorrect order quantity."
    }

    Write-Output "PASS: Create and read"

    $updated = @{
        resourceId = "4221-R1"
        quantity = 2
    } | ConvertTo-Json

    $result = Invoke-RestMethod `
        -Uri "http://localhost:5101/orders/$($order.id)" `
        -Method Put `
        -ContentType "application/json" `
        -Body $updated

    if ($result.quantity -ne 2) {
        throw "Update failed."
    }

    Write-Output "PASS: Update"
} finally {
    Invoke-RestMethod `
        -Uri "http://localhost:5101/orders/$($order.id)" `
        -Method Delete | Out-Null
}

if ((Get-AvailableUnits) -ne $initial) {
    throw "Inventory was not restored."
}

Write-Output "PASS: Cancellation restores inventory"
Write-Output "All functional tests passed."