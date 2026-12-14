# VNPay Sandbox

VNPay stays disabled unless the local environment has `VnPay__Enabled=true`, a test `TmnCode` and a test `HashSecret`. `PublicBaseUrl` is optional locally (see below). The customer payment page only offers VNPay; there is no local simulation action. Do not put merchant credentials in source control.

## Merchant setup

Register a test merchant through the VNPay test portal and obtain `vnp_TmnCode` and `vnp_HashSecret`. Both Sandbox hosts are accepted: `https://sandbox.vnpaytest.vn/paymentv2/vpcpay.html` and, for merchants registered at <https://sandbox.vnpayment.vn/devreg/>, `https://sandbox.vnpayment.vn/paymentv2/vpcpay.html`. Use the host your merchant was registered on. The card numbers on <https://sandbox.vnpaytest.vn/apis/vnpay-demo/> are test payment data; they do not replace the merchant credentials.

## Local run (no tunnel needed)

On a teammate's machine only the merchant credentials are required. Without `PublicBaseUrl`, VNPay returns the browser to the address the customer is using (for example `http://localhost:5074/Customer/Orders/VnPayReturn`). The return carries the same signed fields as the IPN; the application verifies the signature, merchant code and amount, records the result once, and sends the Paid email. A later IPN for the same payment changes nothing.

In PowerShell, from `src\IchigoPrinting`, in one window:

```powershell
$env:VnPay__Enabled = "true"
$env:VnPay__TmnCode = Read-Host "TmnCode"
# Copy only the Hash Secret from the VNPay email, then read it from clipboard.
$env:VnPay__HashSecret = (Get-Clipboard -Raw).Trim()
$env:VnPay__HashSecret.Length # must print 32; prints only the length
$env:VnPay__PaymentUrl = "https://sandbox.vnpayment.vn/paymentv2/vpcpay.html"  # or the vnpaytest host
dotnet run
```

Windows PowerShell 5.1 has no `Read-Host -MaskInput`; read secrets with `-AsSecureString`. Variables apply only to that window.

To also receive the IPN locally, expose port 5074 over HTTPS (for example `cloudflared tunnel --url http://localhost:5074`), set `VnPay__PublicBaseUrl` to that address, open the site through it, and set the merchant IPN URL to `<PublicBaseUrl>/payments/vnpay/ipn`.

### Transaction lookup (querydr)

When the staff or customer order page shows a VNPay attempt with no verified result, the application asks VNPay's `merchant_webapi/api/transaction` (same host as `PaymentUrl`) and records a signed answer. As of 15/12/2026 the Sandbox answers `99 Unexpected error` for both tested merchants, so the lookup records only a note in the staff payment table ("Tra cứu VNPay chưa được: …"). Payments still complete through the return and the IPN.

## Hosting

In the hosting provider's secret/environment-variable settings, configure:

```text
VnPay__Enabled=true
VnPay__TmnCode=<test Terminal Code>
VnPay__HashSecret=<test Hash Secret>
VnPay__PaymentUrl=https://sandbox.vnpaytest.vn/paymentv2/vpcpay.html
VnPay__PublicBaseUrl=https://<your-host-domain>
```

Use the host's public HTTPS domain for `PublicBaseUrl`, and set the merchant IPN URL to `https://<your-host-domain>/payments/vnpay/ipn`. The hosting app must be publicly reachable over HTTPS. Do not use a local URL or a temporary ngrok URL for a deployed app. Keep the Hash Secret in the host's secret store and use test credentials only with the Sandbox endpoint.

Payment is recorded as successful only after a signed VNPay result (IPN, browser return or querydr answer) has been verified against the merchant code, payment reference and amount. Each payment is applied once.
