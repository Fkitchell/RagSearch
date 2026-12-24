import json
import azurefunctions.extensions.bindings.servicebus as servicebus
import azure.functions as func
import logging

app = func.FunctionApp()


@app.service_bus_queue_trigger(
    arg_name="msg",
    queue_name="sbq-ingestion",
    connection="ServiceBusConnection",
    auto_complete_messages=False,
)
def ingest_document(
    msg: servicebus.ServiceBusReceivedMessage,
    actions: servicebus.ServiceBusMessageActions,
):
    try:
        body = b"".join(msg.body).decode("utf-8")
        payload = json.loads(body)
        validate_payload(payload)
        actions.complete(msg)
    except (json.JSONDecodeError, UnicodeDecodeError, InvalidMessageError) as e:
        logging.error("Error occurred while processing the message: %s", e)
        actions.deadletter(
            message=msg,
            deadletter_reason="Invalid message format",
            deadletter_error_description="Invalid message format, with error: %s" % e
        )

def validate_payload(payload):
    is_valid = "documentId" in payload and "content" in payload
    if not is_valid:
        raise InvalidMessageError("Invalid payload", None)
    return is_valid

class InvalidMessageError(Exception):
    """Raised when a ServiceBus message is valid JSON, but is missing fields, and will need to be fixed before processing."""
    def __init__(self, message, exception: Exception):
        super().__init__(message)
        self.message = message
        self.exception = exception
        
    def __str__(self):
        return self.message
