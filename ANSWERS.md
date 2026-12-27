Question 1: 

Suppose we have POST /api/event
with body :
{
"eventId": "evt-1001",
"ticketId": "T-501",
"customerId": "C-100",
"type": "Created",
"status": "Open",
"subject": "Customer cannot log in",
"occurredAt": "2026-10-20T10:30:00Z"
}
 
There should be transaction which does following
create item in db ( events table )
Create item in outbox table with event_id with status "Inprocess"

There should be separate worker will do following

for each item in outbox table with status "InProcess"
1) Publish eventdata to RabbitMq (async)
2) On success of publish- update outbox table set "Published"

There should be Another Separate worker on consumer side
1) On receiving message - handle message ( possible additional DB updates ) + update outbox item to "Handled"
2) send Ack to RabbitMq 

Regarding duplication: 
indepontency key should be used . EventID can be used as indepontency key . 
Will be stored in DB. Before handling - check existance - If exists - return item with HTTP code 200 . 
If not exists - handle. Check and handle ( DB update) - should be same transaction.

EventID - can be served as correlationID  (generated as GUID or can be from http header X-Correlation-Id). The correlationID can be passed to other methods for logging. 
For structured logging Serilog can be used  


Question 2: 

SELECT *
FROM (
  SELECT TicketId, CustomerId, Subject, Status, UpdatedAt
  FROM Tickets
  WHERE CustomerId = :customerId
  ORDER BY UpdatedAt DESC
)
WHERE ROWNUM <= 10;

Index should be on fields CustomerId and UpdatedAt
Command : 
CREATE INDEX idx_tickets_customer_updatedat ON Tickets (CustomerId, UpdatedAt DESC);  --
CustomerId  should be first, becuase first we filter out then order


Question 3: 
1) Possible scenario: SaveChangesAsync succeeds , PublishAsync - failed.
Outbox Should be used . In same transation where db.Events.Add should be added db.outbox.add - with status "inprocess".
Worker (out of code reviewed ) will check outbox table , for each "inprocess" item - call publish . If publish OK - update outbox "published"

2) Race condition possible. Can be added 2 eventrecords with same eventID. Should be prevented on DB level . Contraint UNIQUE on event_id. In code - hanldle duplicate key exception - return 200 - item exists
3) No canellation token passed - need for graceful stopping
4) No validation of eventID - can be passed empty or invalid format 



 

