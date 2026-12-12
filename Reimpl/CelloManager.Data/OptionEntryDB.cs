using System.ComponentModel.DataAnnotations;

namespace CelloManager.Data;


public sealed record OptionEntryDb
{
        [Key, MaxLength(36)] 
        public string Id { get; init; } = string.Empty;

        public string Value { get; init; } = string.Empty;
        
        [MaxLength(100)]
        public string VerifyData { get; init; } = string.Empty;

}