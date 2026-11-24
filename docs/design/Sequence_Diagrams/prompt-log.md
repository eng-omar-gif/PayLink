# Prompt Log – Sequence Diagrams

## Entry 1 – Reviewing the Initial Pay Bill Sequence Diagram

**Task:** Review the initial `Pay Bill` sequence diagram.

**Prompt:**
"Review my Pay Bill sequence diagram for the PayLink system. Check whether the interactions between the API, Authentication, Idempotency, Fraud Checks, Wallet, Biller Adapter, Payment Service, and Notification Service are correct. Identify missing steps, incorrect transitions, and possible financial consistency problems. Make sure the diagram follows the payment lifecycle and the project requirements."

**AI Output:**
The AI reviewed the diagram and identified several issues:
- Idempotency checks must be atomic to prevent duplicate payments.
- The quote must be validated before payment processing.
- Wallet holds and ledger records must be handled consistently.
- Fraud checks must include account status, transaction limits, and velocity checks.
- Biller timeouts must result in an `Unknown` state rather than an automatic refund.
- Notifications should only be sent after a definitive payment outcome.

**Result:** The initial diagram required modifications to improve correctness and financial safety.

---

## Entry 2 – Improving the Pay Bill Sequence Diagram

**Task:** Update the Pay Bill sequence diagram based on the review.

**Prompt:**
"Update the Pay Bill PlantUML sequence diagram based on the identified issues. Add atomic idempotency reservation, quote validation, fraud checks, wallet hold handling, audit recording, and the correct handling of successful, failed, and unknown biller responses. Keep the diagram consistent with PayLink's payment state transitions. Provide the complete updated PlantUML code."

**AI Output:**
The AI provided an updated diagram that included:
- Atomic idempotency reservation.
- Quote validation before processing.
- Fraud and wallet balance checks.
- Holding funds before contacting the biller.
- Audit recording for financial operations.
- Correct handling of `Completed`, `Failed`, and `Unknown` outcomes.
- Notifications after definitive outcomes.

**Result:** The Pay Bill sequence diagram was updated.

---

## Entry 3 – Reviewing the Refund Failed Payment Sequence Diagram

**Task:** Review the initial failed-payment refund/release sequence diagram.

**Prompt:**
"Review my Refund a Failed Payment sequence diagram. Verify the interactions between the Biller, Biller Adapter, Reconciliation, Payment Service, Wallet/Ledger, Audit Log, and Notifications. Check whether the held amount is released safely and whether the payment state transitions are correct. Identify any possible duplicate credits or incorrect notifications."

**AI Output:**
The AI identified important issues:
- A notification must not be sent before the funds are successfully released.
- Hold release must be idempotent to prevent duplicate credits.
- A payment should transition from `Failed` to `Refunded` only after the held funds have actually been released.
- Reconciliation must validate settlement files before using them as proof that a biller did not receive a payment.
- An `Unknown` payment must not be automatically refunded.

**Result:** The diagram needed stronger financial consistency and failure-handling logic.

---

## Entry 4 – Updating the Failed Payment Sequence Diagram

**Task:** Correct the failed-payment funds release flow.

**Prompt:**
"Rewrite the failed-payment sequence diagram in PlantUML. Include the different failure triggers: direct biller refusal, asynchronous callback, and reconciliation. Add settlement-file validation, idempotent hold release, wallet and ledger updates, audit recording, and the correct transition from Failed to Refunded. Make sure the customer notification is sent only after the release succeeds. Provide the complete updated code."

**AI Output:**
The AI generated an updated sequence diagram containing:
- Different triggers for definite payment failure.
- Settlement-file validation during reconciliation.
- Idempotent held-funds release.
- Wallet, ledger, and audit handling.
- `Failed → Refunded` only after successful release.
- Notification delivery only after successful release.

**Result:** The failed-payment sequence diagram was updated.

---

## Entry 5 – Final Consistency Review

**Task:** Check consistency between the two sequence diagrams.

**Prompt:**
"Review both updated sequence diagrams and make sure they are consistent with each other and with the PayLink payment lifecycle. Check the meaning of Failed, Refunded, and Unknown states, verify that funds are not released twice, and ensure that notifications are sent only when the customer-visible outcome is definitive. Provide the final PlantUML code for both diagrams."

**AI Output:**
The AI provided the final versions of:
1. `pay-bill-sequence.puml`
2. `release-held-funds-sequence.puml`

It also recommended renaming the second diagram from `Refund a Failed Payment` to `Release Held Funds After Definite Payment Failure`, because releasing a previously held amount is different from refunding a completed payment.

**Final Result:** Both sequence diagrams were updated to better match the PayLink payment lifecycle and financial consistency requirements.

---

## Human Verification

The team should manually verify:
- PlantUML syntax and successful rendering.
- Consistency with the Payment State Diagram.
- Correct handling of duplicate requests and duplicate release operations.
- No automatic release of funds while a payment is `Unknown`.
- No success or failure notification before the final outcome is confirmed.
