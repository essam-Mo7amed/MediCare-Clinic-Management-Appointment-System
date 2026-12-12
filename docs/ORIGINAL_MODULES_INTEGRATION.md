# Original module integration candidate

## Test scope decision

The clinical branch has no authoring contract for allergies, private narrative, patient-entered history, a follow-up deadline, structured duration or attachment withdrawal. Remove the enhanced input/output assertions for those requirements. Retain the tests for release filtering, original treatment notes, private legacy data, wrong owners, concurrency, replacement, file validation and SQL compensation. The booking reservation test seeds a pre-existing recommendation directly to exercise compatibility. Previously withdrawn attachments must still be inaccessible. Historical migration files and stored data remain intact.
