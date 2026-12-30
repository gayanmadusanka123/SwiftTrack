#!/bin/bash
set -euo pipefail

topics=(
  swifttrack.booking.events
  swifttrack.payment.succeeded
  swifttrack.payment.failed
  swifttrack.payment.refunded
  swifttrack.wms.equipment.events
  swifttrack.inventory.reservation-expired
)

for topic in "${topics[@]}"; do
  /opt/kafka/bin/kafka-topics.sh \
    --bootstrap-server kafka:9092 \
    --create \
    --if-not-exists \
    --topic "$topic" \
    --partitions 1 \
    --replication-factor 1
done
