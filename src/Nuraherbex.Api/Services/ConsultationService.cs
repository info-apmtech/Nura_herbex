using Microsoft.EntityFrameworkCore;
using Nuraherbex.Api.Data;
using Nuraherbex.Shared.Models;

namespace Nuraherbex.Api.Services;

public class ConsultationService(
    NuraDbContext db,
    LeadService leads,
    CustomerAuthService customers,
    WhatsAppService whatsapp,
    ILogger<ConsultationService> log)
{
    private const int DefaultStartHour = 10;
    private const int DefaultEndHour = 19;
    private const int DefaultSlotMinutes = 20;

    /// <summary>Generates 20-minute slots between 10:00 AM and 7:00 PM IST for a given date, checking existing bookings.</summary>
    public async Task<ConsultationSlotsResponse> GetSlotsAsync(DateTime dateIst, long? doctorId = null)
    {
        var dayDate = dateIst.Date;
        var startIst = dayDate.AddHours(DefaultStartHour);
        var endIst = dayDate.AddHours(DefaultEndHour);

        var startUtc = FollowUpService.ToUtc(startIst);
        var endUtc = FollowUpService.ToUtc(endIst);

        var query = db.DoctorConsultations.AsNoTracking()
            .Where(c => c.ScheduledAtUtc >= startUtc && c.ScheduledAtUtc < endUtc && c.Status != ConsultationStatus.Cancelled);

        if (doctorId.HasValue && doctorId > 0)
            query = query.Where(c => c.DoctorEmployeeId == doctorId.Value || c.DoctorEmployeeId == null);

        var booked = await query.ToListAsync();

        var slots = new List<ConsultationSlotDto>();
        var currentIst = startIst;

        while (currentIst < endIst)
        {
            var nextIst = currentIst.AddMinutes(DefaultSlotMinutes);
            var slotUtc = FollowUpService.ToUtc(currentIst);

            var existing = booked.FirstOrDefault(b => Math.Abs((b.ScheduledAtUtc - slotUtc).TotalMinutes) < 15);

            slots.Add(new ConsultationSlotDto
            {
                SlotTimeUtc = slotUtc,
                FormattedTime = $"{currentIst:hh:mm tt} - {nextIst:hh:mm tt}",
                IsAvailable = existing == null,
                BookedConsultationId = existing?.Id
            });

            currentIst = nextIst;
        }

        return new ConsultationSlotsResponse
        {
            Success = true,
            Date = dayDate,
            Slots = slots
        };
    }

    /// <summary>Books a 20-min consultation slot for a lead.</summary>
    public async Task<ApiResult> BookAsync(BookConsultationRequest req, long bookedByEmployeeId, string actorName = "Staff")
    {
        var lead = await db.Leads.FirstOrDefaultAsync(l => l.Id == req.LeadId);
        if (lead is null) return new ApiResult { Success = false, Message = "Lead not found." };

        // Ensure slot is not already booked for same doctor
        var slotMinUtc = req.ScheduledAtUtc.AddMinutes(-req.DurationMinutes + 1);
        var slotMaxUtc = req.ScheduledAtUtc.AddMinutes(req.DurationMinutes);
        var conflict = await db.DoctorConsultations.AnyAsync(c =>
            c.Status != ConsultationStatus.Cancelled &&
            c.ScheduledAtUtc >= slotMinUtc &&
            c.ScheduledAtUtc < slotMaxUtc &&
            (req.DoctorEmployeeId == null || c.DoctorEmployeeId == req.DoctorEmployeeId));

        if (conflict)
            return new ApiResult { Success = false, Message = "This slot is already booked. Please choose another slot." };

        var consultation = new DoctorConsultation
        {
            LeadId = lead.Id,
            DoctorEmployeeId = req.DoctorEmployeeId,
            BookedByEmployeeId = bookedByEmployeeId,
            Type = req.Type,
            Status = ConsultationStatus.Booked,
            ScheduledAtUtc = req.ScheduledAtUtc,
            DurationMinutes = req.DurationMinutes,
            DoctorNotes = req.Notes,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        db.DoctorConsultations.Add(consultation);
        await db.SaveChangesAsync();

        // Update lead tracking without reverting a paid/converted member back to Interested during PaidOnboarding.
        lead.ActiveConsultationId = consultation.Id;
        lead.ConsultationScheduledAt = req.ScheduledAtUtc;
        if (req.Type == ConsultationType.PaidOnboarding)
        {
            lead.Status = LeadStatus.Converted;
            lead.ConvertedAt ??= DateTime.UtcNow;
            lead.CustomerSince ??= DateTime.UtcNow;
            lead.ConsultationStatus = "onboarding_booked";
        }
        else
        {
            if (lead.Status != LeadStatus.Converted && lead.CustomerSince is null)
                lead.Status = LeadStatus.Interested;
            lead.ConsultationStatus = "booked";
        }
        lead.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync();

        log.LogInformation("[Consultation] Lead {LeadId} booked for {ScheduledAt} by {Actor}", lead.Id, req.ScheduledAtUtc, actorName);
        return new ApiResult { Success = true, Message = $"Consultation booked successfully for {FollowUpService.ToIst(req.ScheduledAtUtc):d MMM yyyy, hh:mm tt}." };
    }

    /// <summary>Doctor attaches notes and marks the consultation completed.</summary>
    public async Task<ApiResult> CompleteAsync(long consultationId, CompleteConsultationRequest req, long doctorEmployeeId, string doctorName = "Doctor")
    {
        var consultation = await db.DoctorConsultations.FirstOrDefaultAsync(c => c.Id == consultationId);
        if (consultation is null) return new ApiResult { Success = false, Message = "Consultation record not found." };

        consultation.DoctorNotes = req.DoctorNotes.Trim();
        consultation.RecommendationsJson = req.RecommendationsJson;
        consultation.Status = ConsultationStatus.Completed;
        consultation.CompletedAtUtc = DateTime.UtcNow;
        consultation.CompletedByDoctorId = doctorEmployeeId;
        consultation.UpdatedAt = DateTime.UtcNow;

        var isOnboarding = consultation.Type == ConsultationType.PaidOnboarding;
        if (isOnboarding)
        {
            consultation.SalesFollowUpDone = true;
            consultation.SalesFollowUpOutcome = "onboarding_completed";
            consultation.SalesFollowUpAtUtc = DateTime.UtcNow;
        }

        var lead = await db.Leads.FirstOrDefaultAsync(l => l.Id == consultation.LeadId);
        if (lead is not null)
        {
            lead.ConsultationStatus = isOnboarding ? "onboarding_completed" : "completed_from_doctor";
            lead.UpdatedAt = DateTime.UtcNow;
        }

        await db.SaveChangesAsync();

        log.LogInformation("[Consultation] Consultation {Id} completed by Doctor {Doctor} ({Type})", consultationId, doctorName, consultation.Type);
        return new ApiResult
        {
            Success = true,
            Message = isOnboarding
                ? "Onboarding consultation marked as completed."
                : "Consultation marked as completed. Lead is now moved to 'Completed from Doctor' queue."
        };
    }

    /// <summary>Returns list of consultations for Doctor Portal view.</summary>
    public async Task<ConsultationListResponse> GetDoctorListAsync(long? doctorEmployeeId, DateTime? date = null, string? status = null)
    {
        var query = db.DoctorConsultations.AsNoTracking().AsQueryable();

        if (doctorEmployeeId.HasValue && doctorEmployeeId > 0)
            query = query.Where(c => c.DoctorEmployeeId == doctorEmployeeId.Value || c.DoctorEmployeeId == null);

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<ConsultationStatus>(status, true, out var stEnum))
            query = query.Where(c => c.Status == stEnum);

        if (date.HasValue)
        {
            var dayStartUtc = FollowUpService.ToUtc(date.Value.Date);
            var dayEndUtc = FollowUpService.ToUtc(date.Value.Date.AddDays(1));
            query = query.Where(c => c.ScheduledAtUtc >= dayStartUtc && c.ScheduledAtUtc < dayEndUtc);
        }

        var list = await query.OrderByDescending(c => c.ScheduledAtUtc).Take(150).ToListAsync();
        var leadIds = list.Select(c => c.LeadId).Distinct().ToList();
        var leads = await db.Leads.AsNoTracking().Where(l => leadIds.Contains(l.Id)).ToDictionaryAsync(l => l.Id);
        var staff = await db.Employees.AsNoTracking().ToDictionaryAsync(e => e.Id, e => e.Name);

        var dtos = list.Select(c =>
        {
            var lead = leads.GetValueOrDefault(c.LeadId);
            return new DoctorConsultationDto
            {
                Id = c.Id,
                LeadId = c.LeadId,
                LeadName = lead?.Name ?? "Lead",
                LeadPhone = lead?.Phone ?? "",
                LeadEmail = lead?.Email,
                DoctorEmployeeId = c.DoctorEmployeeId,
                DoctorName = c.DoctorEmployeeId.HasValue ? staff.GetValueOrDefault(c.DoctorEmployeeId.Value) : "Any Doctor",
                BookedByEmployeeId = c.BookedByEmployeeId,
                BookedByName = staff.GetValueOrDefault(c.BookedByEmployeeId) ?? "Staff",
                Type = c.Type,
                Status = c.Status,
                ScheduledAtUtc = c.ScheduledAtUtc,
                DurationMinutes = c.DurationMinutes,
                MeetingUrl = c.MeetingUrl,
                DoctorNotes = c.DoctorNotes,
                CompletedAtUtc = c.CompletedAtUtc,
                Assessment = lead == null ? null : new MidFitAssessmentDto
                {
                    Age = lead.Age,
                    Gender = lead.Gender,
                    HeightCm = lead.HeightCm,
                    WeightKg = lead.WeightKg,
                    TargetWeightKg = lead.TargetWeightKg,
                    Goals = lead.FitnessGoals ?? new(),
                    DietPreference = lead.DietPreference,
                    ActivityLevel = lead.ActivityLevel,
                    Notes = lead.AssessmentNotes
                },
                CreatedAt = c.CreatedAt
            };
        }).ToList();

        return new ConsultationListResponse { Success = true, Consultations = dtos, TotalCount = dtos.Count };
    }

    /// <summary>Returns list of consultations completed by doctor awaiting post-consultation sales follow-up.</summary>
    public async Task<ConsultationListResponse> GetCompletedFromDoctorAsync(long? salesEmployeeId, string? q = null)
    {
        var query = db.DoctorConsultations.AsNoTracking()
            .Where(c => c.Status == ConsultationStatus.Completed && !c.SalesFollowUpDone);

        var list = await query.OrderByDescending(c => c.CompletedAtUtc).Take(150).ToListAsync();
        var leadIds = list.Select(c => c.LeadId).Distinct().ToList();
        var leadMap = await db.Leads.AsNoTracking().Where(l => leadIds.Contains(l.Id)).ToDictionaryAsync(l => l.Id);
        var staff = await db.Employees.AsNoTracking().ToDictionaryAsync(e => e.Id, e => e.Name);

        var dtos = list
            .Where(c =>
            {
                if (!salesEmployeeId.HasValue) return true;
                var lead = leadMap.GetValueOrDefault(c.LeadId);
                return lead?.AssignedToEmployeeId == salesEmployeeId.Value
                    || (lead?.AssignedToEmployeeId is null && c.BookedByEmployeeId == salesEmployeeId.Value);
            })
            .Select(c =>
            {
                var lead = leadMap.GetValueOrDefault(c.LeadId);
                return new DoctorConsultationDto
            {
                Id = c.Id,
                LeadId = c.LeadId,
                LeadName = lead?.Name ?? "Lead",
                LeadPhone = lead?.Phone ?? "",
                LeadEmail = lead?.Email,
                DoctorEmployeeId = c.DoctorEmployeeId,
                DoctorName = c.DoctorEmployeeId.HasValue ? staff.GetValueOrDefault(c.DoctorEmployeeId.Value) : "Doctor",
                Type = c.Type,
                Status = c.Status,
                ScheduledAtUtc = c.ScheduledAtUtc,
                DoctorNotes = c.DoctorNotes,
                CompletedAtUtc = c.CompletedAtUtc,
                Assessment = lead == null ? null : new MidFitAssessmentDto
                {
                    Age = lead.Age,
                    Gender = lead.Gender,
                    HeightCm = lead.HeightCm,
                    WeightKg = lead.WeightKg,
                    TargetWeightKg = lead.TargetWeightKg,
                    Goals = lead.FitnessGoals ?? new(),
                    DietPreference = lead.DietPreference,
                    ActivityLevel = lead.ActivityLevel,
                    Notes = lead.AssessmentNotes
                },
                CreatedAt = c.CreatedAt
            };
        })
        .Where(d => string.IsNullOrWhiteSpace(q) || d.LeadName.Contains(q, StringComparison.OrdinalIgnoreCase) || d.LeadPhone.Contains(q))
        .ToList();

        return new ConsultationListResponse { Success = true, Consultations = dtos, TotalCount = dtos.Count };
    }

    /// <summary>Handles post-consultation sales follow-up branching: Converted (Paid) | Not Interested | Join Later.</summary>
    public async Task<ApiResult> ProcessSalesFollowUpAsync(long consultationId, SalesFollowUpRequest req, long salesEmployeeId, string salesName = "Salesperson")
    {
        var consultation = await db.DoctorConsultations.FirstOrDefaultAsync(c => c.Id == consultationId);
        if (consultation is null) return new ApiResult { Success = false, Message = "Consultation not found." };

        consultation.SalesFollowUpDone = true;
        consultation.SalesFollowUpOutcome = req.Outcome.ToLowerInvariant();
        consultation.SalesFollowUpReason = req.Reason;
        consultation.SalesFollowUpAtUtc = DateTime.UtcNow;
        consultation.SalesFollowUpByEmployeeId = salesEmployeeId;

        var lead = await db.Leads.FirstOrDefaultAsync(l => l.Id == consultation.LeadId);
        if (lead is not null)
        {
            var outcome = req.Outcome.ToLowerInvariant();
            if (outcome == "converted")
            {
                lead.Status = LeadStatus.Converted;
                lead.ConvertedAt ??= DateTime.UtcNow;
                lead.ConvertedByEmployeeId ??= salesEmployeeId;
                lead.CustomerSince ??= DateTime.UtcNow;
                lead.ConsultationStatus = "converted_paid";
                lead.NoAnswerAttempts = 0;
                lead.NoAnswerStartedAt = null;
                lead.LastNoAnswerAt = null;
            }
            else if (outcome == "not_interested")
            {
                lead.Status = LeadStatus.NotInterested;
                lead.ConsultationStatus = "closed_not_interested";
                lead.NoAnswerAttempts = 0;
                lead.NoAnswerStartedAt = null;
                lead.LastNoAnswerAt = null;
                if (!string.IsNullOrWhiteSpace(req.Reason))
                    lead.Notes = (lead.Notes + $" | Not interested: {req.Reason}").TrimStart('|', ' ');
                await leads.CloseOpenManualFollowUpsAsync(lead.Id, "Closed after doctor consultation: Not interested", salesName);
            }
            else if (outcome == "join_later")
            {
                lead.Status = LeadStatus.FollowUp;
                lead.ConsultationStatus = "join_later";
                var dueAt = req.NextFollowUpAtUtc ?? DateTime.UtcNow.AddDays(7);
                await leads.CloseOpenManualFollowUpsAsync(lead.Id, "Replaced by post-consultation Join Later follow-up", salesName);
                db.FollowUps.Add(new FollowUp
                {
                    LeadId = lead.Id,
                    AssignedToEmployeeId = lead.AssignedToEmployeeId ?? salesEmployeeId,
                    Type = "call",
                    Title = "Medfits Post-Consultation Join Later Follow-up",
                    Notes = req.Notes ?? req.Reason ?? "Customer requested to join later after doctor consultation.",
                    DueAt = dueAt,
                    Source = FollowUpSource.Manual,
                    CreatedBy = salesEmployeeId > 0 ? salesEmployeeId.ToString() : salesName,
                    Status = FollowUpStatus.Pending,
                    CreatedAt = DateTime.UtcNow
                });
            }
            lead.UpdatedAt = DateTime.UtcNow;
        }

        await db.SaveChangesAsync();

        log.LogInformation("[Consultation] Post-consultation sales follow-up on #{Id} set to {Outcome} by {Sales}", consultationId, req.Outcome, salesName);
        return new ApiResult { Success = true, Message = $"Sales follow-up saved as '{req.Outcome}'." };
    }

    /// <summary>Sends a MidFit membership payment instruction message via WhatsApp (with graceful fallback when 24h window is closed).</summary>
    public async Task<MidFitPaymentLinkResponse> SendMidFitPaymentLinkAsync(long leadId, MidFitPaymentLinkRequest req, string actorName)
    {
        if (req.Amount <= 0)
            return new MidFitPaymentLinkResponse { Success = false, Message = "Enter a valid membership amount greater than ₹0." };

        var lead = await db.Leads.FirstOrDefaultAsync(l => l.Id == leadId);
        if (lead is null)
            return new MidFitPaymentLinkResponse { Success = false, Message = "Lead not found." };

        var planName = string.IsNullOrWhiteSpace(req.PlanName) ? "Medfits Membership Plan" : req.PlanName.Trim();
        var msgBody = $"Hello {lead.Name} 💪\nYour Medfits *{planName}* membership (₹{req.Amount:N0}) is ready!\nPlease complete the payment and reply with your payment screenshot or Transaction ID so we can immediately schedule your Onboarding Doctor Consultation.";

        var sent = false;
        try
        {
            sent = await whatsapp.SendTextAsync(lead.Phone, msgBody, null, actorName);
            if (sent)
            {
                var convo = await db.Conversations.FirstOrDefaultAsync(c => c.LeadId == lead.Id);
                if (convo is not null) convo.LastOutboundAt = DateTime.UtcNow;
                await db.SaveChangesAsync();
            }
        }
        catch (Exception ex)
        {
            log.LogWarning(ex, "[MidFit] WhatsApp payment message failed for lead {LeadId}", leadId);
        }

        return new MidFitPaymentLinkResponse
        {
            Success = true,
            WhatsAppSent = sent,
            PaymentLinkText = msgBody,
            Message = sent
                ? $"Payment details sent to +{lead.Phone} on WhatsApp. Enter Transaction ID once paid."
                : "Payment request prepared. Auto-WhatsApp was not sent (check 24h window or WhatsApp connection) — share payment details and enter Transaction ID to verify.",
        };
    }

    /// <summary>Verifies MidFit membership payment, creates Customer + Paid Order + Payment, and marks lead Converted (visible in Customer care).</summary>
    public async Task<MidFitConvertResponse> ConvertMidFitMemberAsync(long leadId, MidFitConvertRequest req, long? actorEmployeeId, string actorName)
    {
        if (req.Amount <= 0)
            return new MidFitConvertResponse { Success = false, Message = "Enter a valid membership amount greater than ₹0." };

        var paymentRef = (req.PaymentReference ?? "").Trim();
        if (string.IsNullOrWhiteSpace(paymentRef))
            return new MidFitConvertResponse { Success = false, Message = "Enter the Transaction / Payment Reference ID to verify payment." };

        var lead = await db.Leads.FirstOrDefaultAsync(l => l.Id == leadId);
        if (lead is null)
            return new MidFitConvertResponse { Success = false, Message = "Lead not found." };

        var planName = string.IsNullOrWhiteSpace(req.PlanName) ? "Medfits Membership Plan" : req.PlanName.Trim();
        var rawDigits = new string((lead.Phone ?? "").Where(char.IsDigit).ToArray());
        var canonicalPhone = CustomerAuthService.CanonicalPhone(rawDigits.Length >= 10 ? rawDigits : "9999999999");
        var last10 = canonicalPhone.Length > 10 ? canonicalPhone[^10..] : canonicalPhone;
        var pForms = CustomerAuthService.PhoneForms(canonicalPhone);

        var customerId = !string.IsNullOrWhiteSpace(lead.CustomerId) ? lead.CustomerId : null;
        Customer? customer = customerId is not null
            ? await db.Customers.FirstOrDefaultAsync(c => c.Id == customerId)
            : await db.Customers.FirstOrDefaultAsync(c => pForms.Contains(c.Phone));

        if (customer is null && !string.IsNullOrWhiteSpace(lead.Email))
        {
            var mail = lead.Email.Trim().ToLowerInvariant();
            customer = await db.Customers.FirstOrDefaultAsync(c => c.Email == mail);
        }

        if (customer is null)
        {
            var (createdCustomer, _, err) = await customers.CreateByAdminAsync(new AdminCreateCustomerRequest
            {
                FullName = lead.Name,
                Phone = canonicalPhone,
                Email = lead.Email ?? "",
            });
            if (createdCustomer is not null)
                customer = await db.Customers.FirstOrDefaultAsync(c => c.Id == createdCustomer.Id);
            else
                log.LogWarning("[MidFit] Could not create customer record for lead {LeadId}: {Err}", leadId, err);
        }

        string orderId;
        do { orderId = OrderService.NewOrderId(); }
        while (await db.Orders.AnyAsync(o => o.Id == orderId));

        var now = FollowUpService.Clock();
        var order = new Order
        {
            Id = orderId,
            CreatedAt = now,
            UpdatedAt = now,
            CustomerName = lead.Name,
            CustomerEmail = (lead.Email ?? "").Trim().ToLowerInvariant(),
            CustomerPhone = last10,
            CustomerId = customer?.Id,
            ShippingAddress = customer?.ShippingAddress ?? new AddressDto(),
            Items =
            [
                new OrderItemDto
                {
                    Id = "midfit-membership",
                    Sku = "MIDFIT-PLAN",
                    Name = planName,
                    Price = req.Amount,
                    Quantity = 1,
                    Total = req.Amount,
                }
            ],
            Subtotal = req.Amount,
            TotalAmount = req.Amount,
            PaymentMethod = OrderPaymentMethod.Online,
            PaymentStatus = OrderPaymentStatus.Paid,
            PaymentRef = paymentRef,
            FulfillmentStatus = "DELIVERED",
            Courier = "Medfits Digital",
            DeliveryStatus = "Membership Activated",
            ShippingMode = ShippingMode.Offline,
            OfflineDispatchNote = planName,
            Notes = $"Medfits Membership · {planName} · Ref: {paymentRef} · Verified by {actorName}",
            DeliveryTrackingEvents =
            [
                new TrackingEventDto
                {
                    Status = $"Payment Verified ({paymentRef}) · {planName}",
                    Time = Mapping.TimelineStamp(),
                    Done = true,
                    Active = true,
                }
            ],
        };
        db.Orders.Add(order);
        db.Payments.Add(new Payment
        {
            OrderId = orderId,
            Provider = "MIDFIT",
            GatewayPaymentId = paymentRef,
            Amount = req.Amount,
            Currency = "INR",
            Status = "CAPTURED",
            GatewayResponse = $"{{\"plan\":\"{planName.Replace("\"", "")}\"}}",
            CreatedAt = now,
        });

        LeadStatus? fromStatus = Enum.IsDefined(lead.Status) ? lead.Status : null;
        var changedBy = actorEmployeeId?.ToString() ?? actorName;
        lead.Status = LeadStatus.Converted;
        lead.ConvertedAt ??= now;
        lead.ConvertedByEmployeeId ??= actorEmployeeId ?? lead.AssignedToEmployeeId;
        lead.CustomerSince ??= now;
        if (customer is not null) lead.CustomerId = customer.Id;
        lead.ConsultationStatus = "converted_paid";
        lead.NoAnswerAttempts = 0;
        lead.NoAnswerStartedAt = null;
        lead.LastNoAnswerAt = null;
        lead.UpdatedAt = now;
        if (!string.IsNullOrWhiteSpace(req.Notes))
        {
            var trimmed = req.Notes.Trim();
            lead.Notes = string.IsNullOrWhiteSpace(lead.Notes) ? trimmed : $"{lead.Notes}\n{trimmed}";
        }

        db.LeadStatusHistory.Add(new LeadStatusHistory
        {
            LeadId = lead.Id,
            FromStatus = fromStatus,
            ToStatus = LeadStatus.Converted,
            Note = $"Medfits {planName} (₹{req.Amount:N0}) · Ref: {paymentRef}",
            ChangedBy = changedBy,
            CreatedAt = now,
        });

        if (req.FollowUpId is { } fuId)
        {
            var fu = await db.FollowUps.FirstOrDefaultAsync(f => f.Id == fuId && f.LeadId == lead.Id);
            if (fu is not null && fu.Status == FollowUpStatus.Pending)
            {
                fu.Status = FollowUpStatus.Done;
                fu.CompletedAt = now;
                fu.CompletedBy = changedBy;
                fu.Outcome = $"converted: {planName} · ₹{req.Amount:N0} · Ref: {paymentRef}";
            }
        }

        await leads.CloseOpenManualFollowUpsAsync(lead.Id, "Converted to paid Medfits member", changedBy);

        if (req.ConsultationId is { } cId)
        {
            var c = await db.DoctorConsultations.FirstOrDefaultAsync(x => x.Id == cId);
            if (c is not null)
            {
                c.SalesFollowUpDone = true;
                c.SalesFollowUpOutcome = "converted";
                c.SalesFollowUpAtUtc = now;
                c.SalesFollowUpByEmployeeId = actorEmployeeId;
                c.UpdatedAt = now;
            }
        }
        else
        {
            var pendingDone = await db.DoctorConsultations
                .Where(x => x.LeadId == lead.Id && x.Status == ConsultationStatus.Completed && !x.SalesFollowUpDone)
                .ToListAsync();
            foreach (var c in pendingDone)
            {
                c.SalesFollowUpDone = true;
                c.SalesFollowUpOutcome = "converted";
                c.SalesFollowUpAtUtc = now;
                c.SalesFollowUpByEmployeeId = actorEmployeeId;
                c.UpdatedAt = now;
            }
        }

        await db.SaveChangesAsync();

        log.LogInformation("[MidFit] Lead {LeadId} converted to paid member (Order {OrderId}, Ref {Ref}) by {Actor}", lead.Id, orderId, paymentRef, actorName);
        return new MidFitConvertResponse
        {
            Success = true,
            OrderId = orderId,
            Message = $"Payment verified ({paymentRef})! {lead.Name} is now a paid Medfits member.",
        };
    }
}
