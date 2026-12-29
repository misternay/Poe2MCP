# Trade matching sources

Market.cs, Pricing.cs, Trade.cs and the embedded indexes come from Poe2Market commit 8d848c2ad3450d6b4701cd6b912713c35c349ff0. Poe2MCP builds this snapshot from its own repository. Refresh it when adopting newer matcher fixes. Preserve the RetryAfterSeconds accessor in Pricing.cs and run the packaged worker checks after refreshing.
