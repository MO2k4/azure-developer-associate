# Practice Questions -- Azure Event Grid

## Question 1

You are developing an application that publishes events to an Azure Event Grid custom topic. The events must conform to the CloudEvents v1.0 schema. Which property replaces the `topic` property from EventGridEvent?

A. `subject`
B. `source`
C. `type`
D. `specversion`

<details>
<summary>Answer</summary>

**B. `source`**

In CloudEvents v1.0, `source` replaces `topic`, `type` replaces `eventType`, and `time` replaces `eventTime`.
</details>

---

## Question 2

You subscribe to Event Grid events using a webhook endpoint. During subscription creation, the endpoint returns HTTP 200 but does not include the `validationResponse`. What happens?

A. The subscription is created successfully
B. The subscription creation fails
C. Event Grid retries validation 30 times
D. Event Grid waits 5 minutes for async validation via the validationUrl

<details>
<summary>Answer</summary>

**D. Event Grid waits 5 minutes for the async validation via the validationUrl**

When sync validation fails, Event Grid falls back to async: the endpoint owner can GET the `validationUrl` within 5 minutes.
</details>

---

## Question 3

You need to filter Event Grid events for blobs created in the `images` container with a `.png` extension. Which filter configuration is correct?

A. Event type: `BlobCreated`, Subject begins with: `/blobServices/default/containers/images/`, Subject ends with: `.png`
B. Advanced filter: `data.url` StringContains `images` AND StringEndsWith `.png`
C. Subject begins with: `images`, Subject ends with: `.png`
D. Advanced filter: `data.contentType` StringEquals `image/png`

<details>
<summary>Answer</summary>

**A.** Using event type filter plus `subjectBeginsWith` with the full container path and `subjectEndsWith` with `.png` is the correct and most efficient approach.
</details>

---

## Question 4

You configure an Event Grid subscription with max delivery attempts = 10 and TTL = 30 minutes. An event fails with HTTP 500 on every attempt. After 10 attempts (20 minutes elapsed), what happens?

A. Retries continue until 30 minutes
B. Event is dead-lettered (if configured) or dropped
C. Event is placed in dead-letter queue automatically
D. Event Grid switches to a different endpoint

<details>
<summary>Answer</summary>

**B.** Event Grid stops retrying when **either** limit is hit first. Here, max attempts (10) is reached before TTL (30 min). Dead-lettering must be explicitly configured.
</details>

---

## Question 5

An Event Grid subscription has this advanced filter: `NumberGreaterThan` on `data.quantity` with value 100. An event arrives with `quantity: 100`. Is it delivered?

A. Yes, 100 >= 100
B. No, 100 is not > 100
C. Yes, advanced filters use inclusive comparison
D. No, the key path is invalid

<details>
<summary>Answer</summary>

**B.** `NumberGreaterThan` is strict (>), not >=. Use `NumberGreaterThanOrEquals` to include 100.
</details>

---

## Question 6

You need to publish events to an Event Grid custom topic with time-limited authentication without sharing the access key. What should you use?

A. Microsoft Entra managed identity
B. SAS token in the `aeg-sas-token` header
C. Access key in the `aeg-sas-key` header
D. OAuth 2.0 bearer token

<details>
<summary>Answer</summary>

**B.** SAS tokens are generated from the access key with an expiration, providing time-limited access without exposing the key.
</details>

---

## Question 7

A Storage account has two Event Grid subscriptions: A filters for `BlobCreated`, B accepts all types. A blob is created. How many deliveries?

A. Once (to A or B)
B. Twice (once to each)
C. Once (to A, more specific)
D. Zero (subscriptions conflict)

<details>
<summary>Answer</summary>

**B.** Event Grid fans out. Each subscription independently evaluates events against its filters. Both match, so the event is delivered to both.
</details>

---

## Question 8

Which HTTP status codes cause Event Grid to immediately dead-letter an event without retrying?

A. 400, 403, 413
B. 404, 408, 500
C. 429, 500, 503
D. 400, 404, 500

<details>
<summary>Answer</summary>

**A.** 400, 403, and 413 are non-retryable. 429 and 5xx are retried with exponential backoff.
</details>
