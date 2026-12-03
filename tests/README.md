# Test strategy

The current test suite uses harmless temporary files. Run it with:

```powershell
cd engine
cargo test
```

Do not commit malware samples. For a controlled anti-malware test, obtain the official EICAR test file from its official source and follow the provider's safety guidance. The scanner's local hash list is a toy mechanism, not a production detection database.
