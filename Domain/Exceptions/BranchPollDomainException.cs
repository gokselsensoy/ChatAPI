using System;

namespace Domain.Exceptions
{
    public class BranchPollDomainException : DomainException
    {
        public BranchPollDomainException() { }
        public BranchPollDomainException(string message) : base(message) { }
        public BranchPollDomainException(string message, Exception innerException) : base(message, innerException) { }
    }
}
