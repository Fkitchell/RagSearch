import json
import azurefunctions.extensions.bindings.servicebus as servicebus
import azure.functions as func
import logging

app = func.FunctionApp()

class InvalidMessageError(Exception):
    """Raised when a ServiceBus message is valid JSON, but is missing fields, and will need to be fixed before processing."""
    pass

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
            deadletter_reason="Invalid message format. %s" % e,
            deadletter_error_description="Invalid message format, with error: %s" % e,
        )

def validate_payload(payload):
    is_valid = isinstance(payload, dict)
    if not is_valid:
        raise InvalidMessageError("Payload is not a JSON object.", None)

    if not payload:
        raise InvalidMessageError("Empty payload", None)

    error_msg = ""
    if payload["documentId"] is not str or payload["documentId"].strip() == "":
        is_valid = False
        error_msg += "Invalid documentId"

    if payload["content"] is not str or payload["content"].strip() == "":
        is_valid = False
        error_msg += "Invalid content"

    if not is_valid:
        raise InvalidMessageError(error_msg, None)
