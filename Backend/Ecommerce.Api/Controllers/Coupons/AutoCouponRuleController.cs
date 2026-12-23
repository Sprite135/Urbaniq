using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Asp.Versioning;
using Ecommerce.Application.DTOs.Coupons;
using Ecommerce.Application.Interfaces.Coupons;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Ecommerce.Api.Controllers.Coupons;

[ApiController, ApiVersion("1.0"), Route("api/v{version:apiVersion}/AutoCouponRule"), Authorize(Roles = "Admin")]
public sealed class AutoCouponRuleController(IAutoCouponService service) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 20)
        => Ok(await service.GetAllAutoCouponRulesAsync(pageNumber, pageSize));
    [HttpPost]
    public async Task<IActionResult> Create(CreateAutoCouponRuleDto request)
    {
        try { return Ok(await service.CreateAutoCouponRuleAsync(request)); }
        catch (Exception e) when (e is ArgumentException or ValidationException) { return BadRequest(new { message = e.Message }); }
    }
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, CreateAutoCouponRuleDto request)
    {
        try { var result = await service.UpdateAutoCouponRuleAsync(id, request); return result == null ? NotFound() : Ok(result); }
        catch (Exception e) when (e is ArgumentException or ValidationException) { return BadRequest(new { message = e.Message }); }
    }
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id) => await service.DeleteAutoCouponRuleAsync(id) ? NoContent() : NotFound();
}
