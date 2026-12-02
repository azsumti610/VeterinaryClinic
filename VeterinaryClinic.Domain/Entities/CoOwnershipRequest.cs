using System;
using System.Collections.Generic;
using System.Text;

namespace VeterinaryClinic.Domain.Entities
{
    public class CoOwnershipRequest
    {
        public Guid Id { get; private set; }
        public Guid AnimalId { get; private set; }
        public string RequestedByUserId { get; private set; }
            = string.Empty;
        public string ProposedOwnerId { get; private set; }
            = string.Empty;
        public DateTime RequestedAtUtc { get; private set; }
        public CoOwnershipRequestStatus Status { get; private set; }
        public string? ReviewedByUserId { get; private set; }
        public DateTime? ReviewedAtUtc { get; private set; }
        public string? ReviewReason { get; private set; }
        private CoOwnershipRequest()
        {
        }
        public CoOwnershipRequest(
            Guid animalId,
            string requestedByUserId,
            string proposedOwnerId)
        {
            if (animalId == Guid.Empty)
            {
                throw new ArgumentException(
                    "Липсва идентификатор на животното.");
            }
            if (string.IsNullOrWhiteSpace(requestedByUserId))
            {
                throw new ArgumentException(
                    "Липсва потребителят, подаващ заявката.");
            }
            if (string.IsNullOrWhiteSpace(proposedOwnerId))
            {
                throw new ArgumentException(
                    "Липсва предложеният съсобственик.");
            }
            if (requestedByUserId == proposedOwnerId)
            {
                throw new ArgumentException(
                    "Не можеш да предложиш себе си за съсобственик.");
            }
            Id = Guid.NewGuid();
            AnimalId = animalId;
            RequestedByUserId = requestedByUserId;
            ProposedOwnerId = proposedOwnerId;
            RequestedAtUtc = DateTime.UtcNow;
            Status = CoOwnershipRequestStatus.Pending;
        }
        public void Approve(string reviewedByUserId)
        {
            SetDecision(
                CoOwnershipRequestStatus.Approved,
                reviewedByUserId,
                reason: null);
        }
        public void Reject(
            string reviewedByUserId,
            string reason)
        {
            if (string.IsNullOrWhiteSpace(reason))
            {
                throw new ArgumentException(
                    "При отказ трябва да има причина.");
            }
            if (reason.Length > 1000)
            {
                throw new ArgumentException(
                    "Причината може да е до 1000 символа.");
            }
            SetDecision(
                CoOwnershipRequestStatus.Rejected,
                reviewedByUserId,
                reason.Trim());
        }
        private void SetDecision(
            CoOwnershipRequestStatus status,
            string reviewedByUserId,
            string? reason)
        {
            if (Status != CoOwnershipRequestStatus.Pending)
            {
                throw new InvalidOperationException(
                    "Заявката вече е разгледана.");
            }
            if (string.IsNullOrWhiteSpace(reviewedByUserId))
            {
                throw new ArgumentException(
                    "Липсва потребителят, разгледал заявката.");
            }
            Status = status;
            ReviewedByUserId = reviewedByUserId;
            ReviewedAtUtc = DateTime.UtcNow;
            ReviewReason = reason;
        }
    }
}
