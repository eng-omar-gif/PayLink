namespace PayLink.Domain.Wallet;

public enum LedgerEntryType { FundingCredit = 0, HoldPlaced = 1, HoldCaptured = 2, HoldReleased = 3, TransferDebit = 4, TransferCredit = 5, RefundCredit = 6, AgentCommissionCredit = 7 }
