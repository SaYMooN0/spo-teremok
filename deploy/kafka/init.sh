#!/bin/sh
set -eu

for topic in works roles renders users; do
  /opt/kafka/bin/kafka-topics.sh --bootstrap-server kafka:9092 --create --if-not-exists \
    --topic "teremok.$topic" --partitions 3 --replication-factor 1 \
    --config retention.ms=-1 --config max.message.bytes=8388608
done
