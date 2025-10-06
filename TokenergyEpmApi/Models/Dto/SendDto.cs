namespace TokenergyEpmApi.Models.Dto
{
  
        public record SendDto(string Host, int Port, string? PayloadBase64, int? TimeoutMs);

    
}
