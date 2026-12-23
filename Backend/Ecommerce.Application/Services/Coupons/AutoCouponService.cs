using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using Ecommerce.Application.DTOs.Coupons;
using Ecommerce.Application.Interfaces.Coupons;
using Ecommerce.Domain.Common;
using Ecommerce.Domain.Entities;
using Ecommerce.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Ecommerce.Application.Services.Coupons;

public sealed class AutoCouponService(
    IRepository<AutoCouponRule> rules, IRepository<Coupon> coupons,
    IRepository<User> users, IRepository<Order> orders,
    IRepository<Ecommerce.Domain.Entities.Cart> carts, IUnitOfWork unitOfWork) : IAutoCouponService
{
    private static void Validate(CreateAutoCouponRuleDto dto)
    {
        Validator.ValidateObject(dto, new ValidationContext(dto), true);
        if (dto.TriggerType is not (1 or 5 or 6))
            throw new ArgumentException("Se admiten primera compra, evento y monto mínimo. Los otros disparadores requieren datos adicionales.");
        if (dto.DiscountType == 1 && dto.DiscountValue > 100)
            throw new ArgumentException("El porcentaje no puede superar 100%.");
        if (dto.TriggerType == 5 && (!dto.EventStartDate.HasValue || !dto.EventEndDate.HasValue || dto.EventEndDate <= dto.EventStartDate))
            throw new ArgumentException("El evento requiere un intervalo de fechas válido.");
        if (dto.TriggerType == 6 && (!dto.MinimumPurchaseAmount.HasValue || dto.MinimumPurchaseAmount <= 0))
            throw new ArgumentException("La regla requiere un monto mínimo positivo.");
        if (!System.Text.RegularExpressions.Regex.IsMatch(dto.CouponPrefix, "^[a-zA-Z0-9]{1,10}$"))
            throw new ArgumentException("El prefijo debe tener entre 1 y 10 letras o números.");
    }

    private static void Apply(AutoCouponRule rule, CreateAutoCouponRuleDto dto)
    {
        Validate(dto);
        rule.Name = dto.Name.Trim(); rule.Description = dto.Description.Trim();
        rule.TriggerType = (AutoCouponTriggerType)dto.TriggerType;
        rule.CouponPrefix = dto.CouponPrefix.ToUpperInvariant();
        rule.DiscountType = (CouponDiscountType)dto.DiscountType;
        rule.DiscountValue = dto.DiscountValue; rule.MinOrderAmount = dto.MinOrderAmount;
        rule.MaxUses = dto.MaxUses; rule.MaxUsesPerUser = dto.MaxUsesPerUser;
        rule.ValidityDays = dto.ValidityDays; rule.MinimumPurchaseAmount = dto.MinimumPurchaseAmount;
        rule.EventStartDate = dto.EventStartDate; rule.EventEndDate = dto.EventEndDate;
    }

    public async Task<AutoCouponRuleResponseDto> CreateAutoCouponRuleAsync(CreateAutoCouponRuleDto dto)
    {
        var rule = new AutoCouponRule(); Apply(rule, dto);
        await rules.AddAsync(rule); await unitOfWork.SaveChangesAsync(); return Map(rule, 0);
    }

    public async Task<PagedResult<AutoCouponRuleResponseDto>> GetAllAutoCouponRulesAsync(int pageNumber = 1, int pageSize = 10)
    {
        pageNumber = Math.Max(1, pageNumber); pageSize = Math.Clamp(pageSize, 1, 100);
        var query = rules.Query().Where(r => !r.IsDeleted);
        var list = await query.OrderByDescending(r => r.CreatedAt).Skip((pageNumber - 1) * pageSize).Take(pageSize).ToListAsync();
        var result = new List<AutoCouponRuleResponseDto>();
        foreach (var rule in list) result.Add(Map(rule, await coupons.Query().CountAsync(c => c.AutoCouponRuleId == rule.RuleId)));
        return new PagedResult<AutoCouponRuleResponseDto> { Items = result, TotalCount = await query.CountAsync(), PageNumber = pageNumber, PageSize = pageSize };
    }

    public async Task<AutoCouponRuleResponseDto?> UpdateAutoCouponRuleAsync(int ruleId, CreateAutoCouponRuleDto dto)
    {
        var rule = await rules.Query().SingleOrDefaultAsync(r => r.RuleId == ruleId && !r.IsDeleted);
        if (rule == null) return null;
        Apply(rule, dto); rule.UpdatedAt = DateTime.UtcNow;
        await unitOfWork.SaveChangesAsync();
        return Map(rule, await coupons.Query().CountAsync(c => c.AutoCouponRuleId == ruleId));
    }

    public async Task<bool> DeleteAutoCouponRuleAsync(int ruleId)
    {
        var rule = await rules.Query().SingleOrDefaultAsync(r => r.RuleId == ruleId && !r.IsDeleted);
        if (rule == null) return false;
        rule.IsDeleted = true; rule.DeletedAt = DateTime.UtcNow;
        await unitOfWork.SaveChangesAsync(); return true;
    }

    public async Task<string?> GenerateCouponForUserAsync(int ruleId, Guid userId)
    {
        var rule = await rules.Query().SingleOrDefaultAsync(r => r.RuleId == ruleId && !r.IsDeleted && r.IsActive);
        if (rule == null || !await users.Query().AnyAsync(u => u.UserId == userId && !u.IsBlocked)) return null;
        var existing = await coupons.Query().SingleOrDefaultAsync(c => c.AutoCouponRuleId == ruleId && c.AssignedUserId == userId);
        // A rule grants at most one benefit per account, even after use or soft deletion.
        if (existing != null) return existing.IsDeleted ? null : existing.Code;
        var now = DateTime.UtcNow;
        if (rule.TriggerType == AutoCouponTriggerType.FirstPurchase)
        {
            if (await orders.Query().AnyAsync(o => o.UserId == userId && o.IsPaid)) return null;
        }
        else if (rule.TriggerType == AutoCouponTriggerType.SpecialEvent)
        {
            if (!rule.EventStartDate.HasValue || !rule.EventEndDate.HasValue || now < rule.EventStartDate || now > rule.EventEndDate) return null;
        }
        else if (rule.TriggerType == AutoCouponTriggerType.MinimumPurchase)
        {
            var total = await carts.Query().Where(c => c.UserId == userId).SelectMany(c => c.CartItems)
                .SumAsync(c => (decimal?)((c.Product.Price - c.Product.Discount) * c.Quantity)) ?? 0;
            if (!rule.MinimumPurchaseAmount.HasValue || total < rule.MinimumPurchaseAmount) return null;
        }
        else return null;
        var coupon = new Coupon {
            Code = rule.CouponPrefix + Convert.ToHexString(RandomNumberGenerator.GetBytes(10)),
            AutoCouponRuleId = ruleId, AssignedUserId = userId,
            DiscountType = rule.DiscountType, Value = rule.DiscountValue,
            MinOrderAmount = rule.TriggerType == AutoCouponTriggerType.MinimumPurchase
                ? Math.Max(rule.MinOrderAmount ?? 0, rule.MinimumPurchaseAmount ?? 0) : rule.MinOrderAmount,
            MaxUses = 1, MaxUsesPerUser = 1, StartDate = now,
            EndDate = rule.TriggerType == AutoCouponTriggerType.SpecialEvent
                ? (rule.EventEndDate!.Value < now.AddDays(rule.ValidityDays) ? rule.EventEndDate.Value : now.AddDays(rule.ValidityDays))
                : now.AddDays(rule.ValidityDays), IsActive = true };
        await coupons.AddAsync(coupon);
        try { await unitOfWork.SaveChangesAsync(); }
        catch (DbUpdateException)
        {
            // The unique rule/account index arbitrates concurrent claims across servers.
            // Remove detaches an Added entity; it does not delete the winning coupon.
            coupons.Remove(coupon);
            var winner = await coupons.Query().SingleOrDefaultAsync(c => c.AutoCouponRuleId == ruleId && c.AssignedUserId == userId);
            if (winner == null) throw;
            return winner.IsDeleted ? null : winner.Code;
        }
        return coupon.Code;
    }

    public async Task<List<string>> ClaimEligibleCouponsAsync(Guid userId)
    {
        var ids = await rules.Query().Where(r => r.IsActive && !r.IsDeleted).Select(r => r.RuleId).ToListAsync();
        var result = new List<string>();
        foreach (var id in ids) { var code = await GenerateCouponForUserAsync(id, userId); if (code != null) result.Add(code); }
        return result;
    }

    private static AutoCouponRuleResponseDto Map(AutoCouponRule r, int count) => new() {
        RuleId = r.RuleId, Name = r.Name, Description = r.Description, TriggerType = (int)r.TriggerType,
        CouponPrefix = r.CouponPrefix, DiscountType = (int)r.DiscountType, DiscountValue = r.DiscountValue,
        MinOrderAmount = r.MinOrderAmount, MaxUses = r.MaxUses, MaxUsesPerUser = r.MaxUsesPerUser,
        ValidityDays = r.ValidityDays, MinimumPurchaseAmount = r.MinimumPurchaseAmount,
        EventStartDate = r.EventStartDate, EventEndDate = r.EventEndDate, IsActive = r.IsActive,
        CreatedAt = r.CreatedAt, GeneratedCouponsCount = count };
}
