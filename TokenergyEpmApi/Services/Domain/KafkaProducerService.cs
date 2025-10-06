using Confluent.Kafka;
using System.Text.Json;
using TokenergyEpmApi.Models.Dto.Kafka;
using TokenergyEpmApi.Utils;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Threading;
using System.Threading.Tasks;

namespace TokenergyEpmApi.Services.Domain
{
    public sealed class KafkaProducerService
    {
        private readonly IProducer<string, string> _producer;
        private readonly ILogger<KafkaProducerService> _logger;
        private readonly string _topicRequest;
        private readonly string _topicResponse;
        private readonly string _topicCount;

        private static long _globalCounter = 0;





        public KafkaProducerService(ILogger<KafkaProducerService> logger, IOptions<KafkaOptions> opts)
        {
            _logger = logger;
            _topicRequest = opts.Value.TopicTransactions;
            _topicResponse = opts.Value.TopicTransactionResponse;
            _topicCount = opts.Value.TopicTransactionCount;

            var config = new ProducerConfig
            {
                BootstrapServers = opts.Value.BootstrapServers
            };

            _producer = new ProducerBuilder<string, string>(config).Build();
        }








        // 𒄬 Publica una solicitud de transacción en el tópico de Kafka correspondiente
        public async Task<bool> PublishTransactionRequestAsync(KafkaTransactionDto dto)
        {
            try
            {
                dto.GlobalCounter = Interlocked.Increment(ref _globalCounter);

                var key = dto.TransactionId;
                var value = JsonSerializer.Serialize(dto, AppJsonContext.Default.KafkaTransactionDto);

                var result = await _producer.ProduceAsync(_topicRequest, new Message<string, string>
                {
                    Key = key,
                    Value = value
                });

                _logger.LogInformation(
                    "Solicitud {TxId} (Counter={Counter}) publicada en Kafka Topic {Topic} Partition {Partition}",
                    dto.TransactionId, dto.GlobalCounter, _topicRequest, result.Partition);

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error publicando solicitud {TxId} en Kafka", dto.TransactionId);
                return false;
            }
        }









        // 𒄬 Publica una respuesta de transacción en el tópico de Kafka correspondiente
        public async Task<bool> PublishTransactionResponseAsync(KafkaTransactionResponseDto dto)
        {
            try
            {
                var key = dto.TransactionId;
                var value = JsonSerializer.Serialize(dto, AppJsonContext.Default.KafkaTransactionResponseDto);

                var result = await _producer.ProduceAsync(_topicResponse, new Message<string, string>
                {
                    Key = key,
                    Value = value
                });

                _logger.LogInformation(
                    "Respuesta {TxId} (Global={Global}, HSM={Hsm}) publicada en Kafka Topic {Topic} Partition {Partition}",
                    dto.TransactionId, dto.GlobalCounter, dto.HsmCounter, _topicResponse, result.Partition);

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error publicando respuesta {TxId} en Kafka", dto.TransactionId);
                return false;
            }
        }









        // 𒄬 Publica un contador global y de HSM en el tópico de Kafka correspondiente
        public async Task<bool> PublishCountAsync(KafkaCountDto dto)
        {
            try
            {
                var value = JsonSerializer.Serialize(dto, AppJsonContext.Default.KafkaCountDto);

                var result = await _producer.ProduceAsync(_topicCount, new Message<string, string>
                {
                    Key = dto.TransactionId,
                    Value = value
                });

                _logger.LogInformation(
                    "Contador Global={Global} Hsm={Hsm} publicado en Kafka Topic {Topic} Partition {Partition}",
                    dto.GlobalCount, dto.HsmCount, _topicCount, result.Partition);

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error publicando contador Global={Global} Hsm={Hsm} en Kafka",
                    dto.GlobalCount, dto.HsmCount);
                return false;
            }
        }






    }
}
