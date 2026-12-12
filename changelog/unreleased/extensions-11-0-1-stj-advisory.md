type: fix

Generated `cwconsole` and `cwconsole-aot` projects reference `Microsoft.Extensions.Hosting` 11.0.1 (and `Microsoft.Extensions.Configuration.Binder` 11.0.1), so restore no longer fails on the `System.Text.Json` 11.0.0 security advisory (GHSA-jhxf-6qff-p2jg).
