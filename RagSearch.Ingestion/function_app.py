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
        payload = json.loads(str(msg))
        logging.info(f"Processed payload: {payload}")
        actions.complete(msg)
    except (json.JSONDecodeError, UnicodeDecodeError) as e:
        logging.error("Error occurred while processing the message: %s", e)
        actions.deadletter(
            message=msg,
            deadletter_reason="Invalid message format",
            deadletter_error_description=f"Invalid message format, with error: {str(e)}, message: {str(msg)}"
        )
        return
