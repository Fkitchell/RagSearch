import json

import azure.functions as func
import logging

app = func.FunctionApp()

@app.service_bus_queue_trigger(
    arg_name="msg",
    queue_name="sbq-ingestion",
    function_name="ingest_document",
    connection="ServiceBusConnection",
)
def ingest_document(msg: func.ServiceBusMessage):
    try:
        body = msg.get_body().decode("utf-8")
        logging.info("Python ServiceBus Queue trigger retrieved a message: %s", body)

        payload = json.loads(body)
    except (json.JSONDecodeError, UnicodeDecodeError) as e:
        # dead-letter here
        pass
        return