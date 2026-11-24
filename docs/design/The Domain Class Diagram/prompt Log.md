# PayLink – Prompt Log

**Project:** PayLink – Digital Wallet and Bill Payment System  
**Deliverable:** Domain Class Diagram  
**AI Tool Used:** Claude  
**Purpose:** To use AI assistance to analyze the project requirements, generate the Domain Class Diagram using PlantUML, and iteratively improve its accuracy and completeness.

---

## Entry 1 – Requirements Understanding

**Objective:** Understand the project requirements before generating the diagram.

**Prompt:**

"Read the attached PayLink Requirements Pack carefully. Identify the main domain entities, value objects, enums, and relationships required by the system. Focus on Accounts and Wallets, Ledger, Billers, Payments, Fees, Commissions, Refunds, Notifications, Reconciliation, and Audit Logging. Consider the User Stories, Functional Requirements, Business Rules, and payment lifecycle. Do not generate the diagram yet. First provide a structured analysis of the domain model."

**AI Response Summary:**

The AI identified the main domain areas and suggested the important classes and their responsibilities.

**Evaluation:**

The response provided a useful starting point for understanding the system and organizing its domain concepts.

---

## Entry 2 – Initial Domain Class Diagram

**Objective:** Generate the first version of the Domain Class Diagram.

**Prompt:**

"Based on the attached PayLink Requirements Pack and your previous analysis, generate a complete Domain Class Diagram using PlantUML. Organize the classes into logical packages. Include meaningful attributes, operations, relationships, inheritance where appropriate, and multiplicities. Follow the project requirements and avoid including controllers, repositories, DTOs, or UI classes. Return complete standalone PlantUML source code."

**AI Response Summary:**

The AI generated a detailed PlantUML diagram containing multiple packages, classes, enums, attributes, and relationships.

**Evaluation:**

The initial diagram covered most major domain areas, but it required further review to ensure that all relationships, multiplicities, and business rules were represented correctly.

---

## Entry 3 – First Improvement: Payment Lifecycle and Refund Rules

**Objective:** Correct potential mistakes in the initial diagram concerning payment states and refunds.

**Problem Identified in the First Draft:**

The initial design could incorrectly represent a completed payment as transitioning directly to Refunded, or allow an Unknown payment to be refunded before confirming that the biller did not receive the payment.

**Improved Prompt:**

"Review the Payment lifecycle in section 2.5 of the PayLink Requirements Pack.

Correct the PaymentStatus model so that it allows only the explicitly permitted transitions:

- Initiated → FundsHeld
- Initiated → Rejected
- FundsHeld → SentToBiller
- SentToBiller → Completed
- SentToBiller → Failed
- SentToBiller → Unknown
- Unknown → Completed
- Unknown → Failed

Completed, Rejected, and Refunded are final states.

An Unknown payment must retain its hold until a definitive result is established. Do not refund it automatically.

Also, do not change the original Completed state when processing a completed-payment refund. Represent the refund as a separate adjustment linked to the original payment, following the requirements and decisions in the requirements pack.

Update the PlantUML code without unnecessarily redesigning the existing model."

**AI Response Summary:**

The AI was instructed to correct the payment lifecycle and represent completed-payment refunds separately from the original payment.

**Evaluation:**

This refinement makes the payment model more consistent with section 2.5 and avoids incorrectly reopening final payment states.

---

## Entry 4 – Second Improvement: Wallet and Ledger Relationships

**Objective:** Improve the representation of financial transactions and ledger ownership.

**Problem Identified in the First Draft:**

The initial design did not make the relationship between LedgerEntry, Wallet, and SystemAccount sufficiently clear. This could allow an ambiguous ledger entry without a clearly defined financial account.

**Improved Prompt:**

"Review the Wallet and Ledger model carefully.

Apply the following requirements:

1. Every wallet balance change must be represented by ledger entries.
2. Wallet balances must be derived from ledger entries and must not be directly overwritten.
3. Money must be held before contacting the biller.
4. Failed payments must release the entire hold.
5. Unknown payments must retain their holds until a definitive result is established.
6. Every financial movement must be auditable.

Review the relationships between LedgerEntry, Wallet, and SystemAccount. Make the intended account association clear and document the constraint that each ledger entry must belong to exactly one financial account.

Do not introduce relationships or attributes that contradict the requirements. Return the complete updated PlantUML source code."

**AI Response Summary:**

The AI was asked to clarify ledger ownership and improve the representation of holds, releases, and financial movements.

**Evaluation:**

This refinement improves the financial consistency of the model and makes the ledger responsibilities easier to understand.

---

## Entry 5 – Final Review and Validation

**Objective:** Produce and validate the final Domain Class Diagram.

**Prompt:**

"Review and improve the current PayLink Domain Class Diagram without redesigning it from scratch.

Make the following corrections:

1. Add minAmount and maxAmount attributes to BillerService.
2. Add a MessageTemplate class in the Notifications package, with appropriate attributes and relationships to Notification.
3. Consider adding a daily report/summary class for FR-28, covering payment totals, principal amounts, fees, commissions, and failures per biller.
4. Review LedgerEntry relationships to ensure that exactly one of Wallet or SystemAccount is associated with each entry. Make this constraint clear in the model.
5. Review all relationships and multiplicities for correctness.
6. Verify that PaymentStatus transitions exactly match section 2.5 of the project brief.
7. Do not invent new business rules or change existing confirmed requirements.
8. Preserve all correct existing classes and relationships.
9. Ensure the final PlantUML code is syntactically valid and can be rendered.

Return the complete updated PlantUML source code, not just the modified parts.

Also provide a short list of changes made and explain any assumptions that still need team confirmation."

**AI Response Summary:**

The AI reviewed the existing diagram, applied the requested corrections, and returned an updated standalone PlantUML source code with a list of modifications and remaining assumptions.

**Evaluation:**

The final version was intended to improve completeness, consistency, readability, and traceability to the PayLink requirements.

---

## Final Outcome

The AI-assisted process was performed iteratively rather than relying on a single generated answer. The prompts were refined to address identified issues and improve alignment with the requirements.

The final Domain Class Diagram should be checked against the PayLink Requirements Pack, especially the payment lifecycle, wallet and ledger rules, refund handling, multiplicities, and functional requirements, before submission.