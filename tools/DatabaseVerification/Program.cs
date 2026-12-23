using Ecommerce.Application.Services.Coupons;
using Ecommerce.Domain.Entities;
using Ecommerce.Infrastructure.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

// The fixture writes and rolls back records. It must never target the application database.
const string database = "Urbaniq_IntegrityTests";
var connection = Environment.GetEnvironmentVariable("URBANIQ_INTEGRITY_CONNECTION")
    ?? "Server=(localdb)\\MSSQLLocalDB;Database=Urbaniq_IntegrityTests;Trusted_Connection=True;TrustServerCertificate=True;";
if (!new SqlConnectionStringBuilder(connection).InitialCatalog.Equals(database, StringComparison.OrdinalIgnoreCase))
    throw new InvalidOperationException("This verification only accepts Urbaniq_IntegrityTests.");
var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(connection).Options;
var passed = 0;
void Check(bool valid, string message) { if (!valid) throw new Exception(message); passed++; Console.WriteLine("PASS " + message); }
using(var db = new AppDbContext(options)) {
    Check(!db.Database.HasPendingModelChanges(), "EF model matches the migration snapshot");
    Check(!(await db.Database.GetPendingMigrationsAsync()).Any(), "All migrations are applied on the test database");
    Check(!await db.Products.AnyAsync(p => p.Image != "" && !p.ProductImages.Any()), "Existing primary images have gallery records");
    await using var transaction = await db.Database.BeginTransactionAsync();
    var user = await db.Users.FirstAsync(); var existingOrder = await db.Orders.FirstAsync();
    var coupon = new Coupon { Code = "SCHEMAFIXTURE", DiscountType = CouponDiscountType.Percentage, Value = 10, StartDate = DateTime.UtcNow, EndDate = DateTime.UtcNow.AddDays(1) };
    db.Coupons.Add(coupon); await db.SaveChangesAsync();
    var sqlConnection = (SqlConnection)db.Database.GetDbConnection();
    var sqlTransaction = (SqlTransaction)transaction.GetDbTransaction();
    async Task<bool> Rejected(Guid userId, Guid orderId) {
        using var cmd = new SqlCommand("INSERT INTO dbo.CouponUsers(CouponId,UserId,OrderId,UsedAt,DiscountAmount) VALUES(@coupon,@user,@order,SYSUTCDATETIME(),1)",sqlConnection,sqlTransaction);
        cmd.Parameters.AddWithValue("@coupon",coupon.CouponId);cmd.Parameters.AddWithValue("@user",userId);cmd.Parameters.AddWithValue("@order",orderId);
        try { await cmd.ExecuteNonQueryAsync(); return false; } catch(SqlException e) when(e.Number == 547) { return true; }
    }
    Check(await Rejected(Guid.NewGuid(),existingOrder.OrderId), "SQL rejects coupon usage for a nonexistent user");
    Check(await Rejected(user.UserId,Guid.NewGuid()), "SQL rejects coupon usage for a nonexistent order");
    var order = new Order { OrderId = Guid.NewGuid(), TransactionId = Guid.NewGuid().ToString(), PaymentMethod = "cod", AddressId = null, UserId = null, AddressSnapshotJson = "{}" };
    db.Orders.Add(order); await db.SaveChangesAsync();
    var item = new OrderItem { OrderItemId = Guid.NewGuid(), OrderId = order.OrderId, ProductId = null, ProductVariantId = null, ProductNameSnapshot = "Historical", Quantity = 1, UnitPrice = 10, TotalPrice = 10, SelectedColor = "Default", SelectedSize = "Standard" };
    db.OrderItems.Add(item); await db.SaveChangesAsync();
    Check(await db.OrderItems.AnyAsync(x => x.OrderItemId == item.OrderItemId), "SQL accepts historical lines and address snapshots without live links");
    var product = await db.Products.FirstAsync();
    var service = new CouponService(new Repository<Coupon>(db), new Repository<CouponCategory>(db), new Repository<CouponProduct>(db), new Repository<CouponUser>(db), new Repository<Category>(db), new Repository<Product>(db), new UnitOfWork(db), null!);
    var definition = await service.CreateCouponAsync(new() { Code = "SQLJOINFIXTURE", DiscountType = 1, Value = 10, ApplicableCategoryIds = new() { product.CategoryId }, ExcludedProductIds = new() { product.Id } });
    for(var i=0;i<2;i++) await service.UpdateCouponAsync(definition.CouponId, new() { ApplicableCategoryIds = new() { product.CategoryId }, ExcludedProductIds = new() { product.Id } });
    Check(await db.CouponCategories.CountAsync(c => c.CouponId == definition.CouponId) == 1, "Repeated coupon edits preserve composite-key associations");
    Check(!(await service.ValidateCouponAsync(new() { Code = definition.Code, CartTotal = 100, ProductIds = new() { product.Id }, CategoryIds = new() { product.CategoryId } })).IsValid, "SQL-backed coupon validation enforces product exclusions");
    await service.UpdateCouponAsync(definition.CouponId, new() { ExcludedProductIds = new() });
    Check((await service.ValidateCouponAsync(new() { Code = definition.Code, CartTotal = 100, ProductIds = new() { product.Id }, CategoryIds = new() { product.CategoryId } })).IsValid, "Clearing exclusions persists correctly in SQL Server");
    await transaction.RollbackAsync();
}
int ruleId; Guid account;
using(var db = new AppDbContext(options)) {
    account = await db.Users.Where(u => !u.IsBlocked).Select(u => u.UserId).FirstAsync();
    var rule = new AutoCouponRule { Name = "Concurrent integrity fixture", TriggerType = AutoCouponTriggerType.SpecialEvent, CouponPrefix = "QA", DiscountType = CouponDiscountType.Percentage, DiscountValue = 10, EventStartDate = DateTime.UtcNow.AddDays(-1), EventEndDate = DateTime.UtcNow.AddDays(1) };
    db.AutoCouponRules.Add(rule); await db.SaveChangesAsync(); ruleId = rule.RuleId;
}
try {
    var codes = await Task.WhenAll(Enumerable.Range(0,6).Select(async _ => {
        using var db = new AppDbContext(options);
        var service = new AutoCouponService(new Repository<AutoCouponRule>(db),new Repository<Coupon>(db),new Repository<User>(db),new Repository<Order>(db),new Repository<Cart>(db),new UnitOfWork(db));
        return await service.GenerateCouponForUserAsync(ruleId,account);
    }));
    Check(codes.All(c => c != null) && codes.Distinct().Count() == 1, "Concurrent benefit claims return the same code");
    using var db = new AppDbContext(options);
    Check(await db.Coupons.CountAsync(c => c.AutoCouponRuleId == ruleId && c.AssignedUserId == account) == 1, "Unique rule/account index prevents duplicate benefits");
} finally {
    using var db = new AppDbContext(options);
    await db.Coupons.IgnoreQueryFilters().Where(c => c.AutoCouponRuleId == ruleId).ExecuteDeleteAsync();
    await db.AutoCouponRules.IgnoreQueryFilters().Where(r => r.RuleId == ruleId).ExecuteDeleteAsync();
}
Console.WriteLine($"{passed}/{passed} SQL Server verification checks passed; fixtures rolled back or removed.");
