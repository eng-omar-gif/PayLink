# Prompt Log – PayLink Phase 1 Use Case Diagram

**Project:** PayLink – Advanced Software Engineering  
**Role:** Architecture & Design Lead  
**AI Tool:** Claude / ChatGPT  
**Deliverable:** UML Use Case Diagram  
**Notation:** PlantUML

## Prompt 1 – Initial Use Case Diagram Generation

**Objective:** Generate the initial Use Case Diagram based on the PayLink Phase 1 Requirements Pack.

**Prompt Used:**

"Read and analyze the PayLink Phase 1 Requirements Pack carefully. Generate a complete UML Use Case Diagram using PlantUML.

Include all relevant actors and use cases from US-01 to US-29. Show the system boundary, actor associations, and relationships between use cases using `<<include>>` and `<<extend>>` where appropriate.

Preserve the original use case IDs, FR references, and Must / Should / Could priorities. Mark inferred requirements explicitly. Keep NetCo optional and excluded from the current operational scope according to D-13.

Return complete, valid, and renderable PlantUML code."

**AI Response / Result:**

The AI generated an initial Use Case Diagram containing the main actors, use cases, packages, and relationships.

**Evaluation:**

The initial diagram provided a useful starting point, but some relationships and business rules required further validation.

---

## Prompt 2 – Initial Logical Review

**Objective:** Review the logical correctness of the generated Use Case Diagram.

**Prompt Used:**

"Act as a Senior Software Architect and UML Expert. Review the generated PayLink Use Case Diagram.

Check whether all actors are associated with the correct use cases. Review all `<<include>>` and `<<extend>>` relationships and verify that they follow UML semantics.

Check whether the diagram correctly represents payment processing, wallet operations, biller integration, notifications, agent payments, and refund functionality.

Identify incorrect, missing, redundant, or misleading relationships. Provide corrections and explain the reasons behind them."

**AI Response / Result:**

The AI identified several areas requiring clarification, particularly the relationships involving payment processing, idempotency, payment limits, Unknown payment handling, and asynchronous callbacks.

**Evaluation:**

The review showed that the diagram needed more precise business-rule representation rather than relying only on general UML relationships.

---

## Prompt 3 – First Improvement: Payment Lifecycle and Unknown Payments

**Objective:** Correct the payment lifecycle logic and prevent incorrect handling of Unknown payments.

**Problem Identified in the Previous AI Output:**

The previous diagram did not clearly distinguish between a payment timeout and a definitive payment failure. This could incorrectly suggest that held funds are released automatically when a payment becomes Unknown.

**Improved Prompt Used:**

"Review and correct the payment-processing logic in the PayLink Use Case Diagram.

Ensure that:

1. US-09 includes the mandatory payment-processing behaviors, including idempotency, fee calculation, payment-limit validation, fund holding, lifecycle enforcement, and biller communication.
2. US-13 represents conditional status-only re-query behavior when a payment enters Unknown after the 10-second timeout.
3. Unknown payments retain their held funds.
4. Re-queries use the original payment reference and never resubmit the payment.
5. The maximum number of re-queries is three, at 1, 5, and 15 minutes.
6. Funds are released only after a definitive Failed result.
7. Timeout or retry exhaustion must never automatically trigger a refund or release.

Preserve the original use case IDs and requirements."

**AI Response / Result:**

The AI revised the payment-related relationships and clarified the distinction between Unknown and Failed outcomes.

**Improvement:**

The prompt explicitly defined the timeout behavior, fund-holding rule, and status re-query restrictions to eliminate ambiguity in the payment lifecycle.

---

## Prompt 4 – Second Improvement: TopUpNet Callback and Notification Logic

**Objective:** Correct asynchronous callback processing and notification relationships.

**Problem Identified in the Previous AI Output:**

The previous modeling approach risked representing the TopUpNet callback as part of the synchronous payment request. It also needed clearer separation between payment outcomes and notification delivery failures.

**Improved Prompt Used:**

"Correct the TopUpNet callback and notification logic in the PayLink Use Case Diagram.

Apply the following rules:

1. US-14 (Handle TopUpNet callback once) must be an independent use case initiated by the TopUpNet external actor.
2. Do not model the callback as a mandatory extension of the synchronous US-09 payment request.
3. TopUpNet acceptance must not be treated as payment completion.
4. The callback must be correlated with the original payment and processed only once.
5. Duplicate callbacks must be ignored and logged.
6. US-22 (Send completion / failure SMS and push) is conditional on the payment reaching Completed or Failed.
7. US-23 (Retry failed notification, maximum 3) extends US-22 only when notification delivery fails.
8. Notification failure must never change the payment outcome or trigger payment resubmission.

Use correct UML relationship directions and preserve the existing use case IDs."

**AI Response / Result:**

The AI revised the callback representation as an independently triggered use case and clarified the conditional notification retry relationship.

**Improvement:**

The improved prompt separated asynchronous biller communication from synchronous payment processing and distinguished notification retries from payment retries.

---

## Prompt 5 – Actor Associations and Authorization Boundaries

**Objective:** Validate actor associations and ensure that each actor has only the responsibilities permitted by the requirements.

**Prompt Used:**

"Review all actor associations in the PayLink Use Case Diagram.

Verify the authorization boundaries for:

- Customer: own account, wallet, inquiry, payment, and refund request.
- Agent: payment on behalf of a consenting customer only.
- Admin: catalog management, fee and limit configuration, verification approval, and authorized audit/report access.
- Support Employee: investigation, account blocking/unblocking, and eligible refund approval.
- ElectroCo and AquaCo: only their supported biller operations.
- TopUpNet: mobile top-up integration and independently initiated callback processing.
- SMS / Push Providers: notification delivery.
- NetCo: visually greyed out and excluded from current operational scope under D-13.

Ensure Support cannot manually override payment states or wallet balances.

Keep the generalized Biller actor only if it improves UML clarity. Avoid redundant or misleading associations."

**AI Response / Result:**

The AI reviewed the actor associations and clarified the separation of responsibilities between customers, agents, administrative users, support employees, and external systems.

**Evaluation:**

This step improved the accuracy of the actor model and reduced the risk of assigning unsupported permissions or responsibilities.

---

## Prompt 6 – Final Integrated Review and PlantUML Correction

**Objective:** Produce the final corrected Use Case Diagram while preserving the original project scope and requirements.

**Final Improved Prompt Used:**

"Review and improve ONLY the PayLink Phase 1 Use Case Diagram provided.

Act as a Senior Software Architect and UML Expert. Correct all UML relationships, actor associations, and business-rule representations while preserving the original requirements and scope.

Follow these constraints:

- Preserve all existing use cases from US-01 to US-29.
- Preserve their original IDs, FR references, and Must / Should / Could priorities.
- Keep US-29 explicitly marked as [INFERRED].
- Keep NetCo optional and excluded from the current operational scope according to D-13.
- Do not invent new functional requirements.
- Correct the relationships involving US-09, US-10, US-11, US-12, US-13, US-14, US-15, US-16, US-17, US-18, US-19, US-22, US-23, and US-27.
- Ensure all `<<include>>` and `<<extend>>` relationships follow UML semantics.
- Add concise notes for payment holds, Unknown handling, TopUpNet callbacks, agent authorization and commission, refunds, and audit requirements.
- Preserve the existing package organization and color legend.
- Use valid PlantUML syntax and correct arrow directions.

Return:
1. A summary of the corrections.
2. The complete corrected PlantUML Use Case Diagram in one code block.
3. Assumptions and unresolved decisions.
4. A traceability check confirming that US-01 through US-29 and their original priorities are preserved.

Do not generate any other UML diagram. Return the complete, compilable Use Case Diagram only."

**AI Response / Result:**

The AI was instructed to produce the final integrated version of the Use Case Diagram, incorporating the corrections identified during the previous review stages.

**Final Evaluation:**

The final prompt combines the logical, behavioral, and authorization corrections into one controlled revision request. It also requires traceability and preservation of the original project scope.

---

## Overall Conclusion

The prompt-engineering process improved the quality of the PayLink Use Case Diagram through several iterations.

The main improvements were:

1. More accurate use of UML `<<include>>` and `<<extend>>` relationships.
2. Correct representation of Unknown payment behavior and fund holding.
3. Independent modeling of asynchronous TopUpNet callbacks.
4. Clear separation between payment processing and notification retries.
5. Correct actor associations and authorization boundaries.
6. Accurate representation of agent commission and optional refund rules.
7. Preservation of all original use case IDs, priorities, and requirement traceability.

**Result:** A more accurate, consistent, and requirements-driven UML Use Case Diagram suitable for the PayLink Phase 1 university project submission.