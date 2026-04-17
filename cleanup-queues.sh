#!/bin/bash

# Cleanup RabbitMQ Queues Script
# This script purges stuck messages from RabbitMQ queues

set -e

echo "🧹 Cleaning RabbitMQ Queues..."
echo ""

RABBITMQ_URL="http://guest:guest@localhost:15672/api"
VHOST="%2F"  # URL-encoded /

# Function to purge queue
purge_queue() {
    local queue=$1
    echo "Purging queue: $queue"
    
    curl -s -X POST "$RABBITMQ_URL/queues/$VHOST/$queue/contents" \
        -H "Content-Type: application/json" \
        -d '{}' > /dev/null
    
    echo "  ✅ Purged"
}

# Purge all email queues
echo "Purging email queues..."
purge_queue "cuemasters.email.send"
purge_queue "cuemasters.email.retry"
purge_queue "cuemasters.email.dead"

echo ""
echo "✅ All queues cleaned!"
echo ""

# Show queue status
echo "📊 Queue Status:"
curl -s "$RABBITMQ_URL/queues/$VHOST" | grep -o '"name":"cuemasters[^"]*","[^}]*"messages":[0-9]*' | sed 's/"name":"//g' | sed 's/","[^}]*"messages":/: /g' | sed 's/"//g'

echo ""
echo "Ready for fresh email tests! 🚀"
