using ExceptionHandling.Examples;
using ExceptionHandling.Examples.Controllers;
using ExceptionHandling.Examples.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace ExceptionHandling.Tests;

// Verifies the compilable examples in /examples, so they cannot drift from the library.
public class ExamplesTests
{
    private static TController Create<TController>() where TController : ControllerBase
    {
        var services = new ServiceCollection();
        services.AddReplyExamples();
        var provider = services.BuildServiceProvider();

        var controller = ActivatorUtilities.CreateInstance<TController>(provider);
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { RequestServices = provider }
        };
        controller.ProblemDetailsFactory = new DefaultProblemDetailsFactory(Options.Create(new ApiBehaviorOptions()));

        return controller;
    }

    // ---- Todo: Reply<Todo, TodoError>, both interfaces, registered mapper ----

    [Fact]
    public void Todo_Get_ExistingTodo_ReturnsOk()
    {
        var result = Create<TodosController>().Get(1);

        Assert.Equal("Write docs", Assert.IsType<Todo>(Assert.IsType<OkObjectResult>(result.Result).Value).Title);
    }

    [Fact]
    public void Todo_Get_MissingTodo_UsesStatusFromTheError()
    {
        var result = Create<TodosController>().Get(99);

        var obj = Assert.IsType<ObjectResult>(result.Result);
        Assert.Equal(404, obj.StatusCode);
        Assert.Equal("Todo 99 was not found", Assert.IsType<TodoError>(obj.Value).Message);
    }

    [Fact]
    public void Todo_Create_Validation_Conflict_Success()
    {
        var controller = Create<TodosController>();

        Assert.Equal(400, Assert.IsType<ObjectResult>(controller.Create(new("", "d", 1)).Result).StatusCode);
        Assert.Equal(409, Assert.IsType<ObjectResult>(controller.Create(new("Write docs", "d", 1)).Result).StatusCode);

        var created = Assert.IsType<Todo>(Assert.IsType<OkObjectResult>(controller.Create(new("New", "d", 1)).Result).Value);
        Assert.Equal(3, created.Id);
    }

    [Fact]
    public void Todo_Rename_LockedTodo_UsesHttpErrorWith423()
    {
        var result = Create<TodosController>().Rename(2, "x");

        var obj = Assert.IsType<ObjectResult>(result.Result);
        Assert.Equal(423, obj.StatusCode);
        Assert.Equal("Todo 2 is locked", Assert.IsType<TodoError>(obj.Value).Message);
    }

    [Fact]
    public void Todo_Rename_MissingTodo_PassesTheFailureThrough()
    {
        var result = Create<TodosController>().Rename(99, "x");

        Assert.Equal(404, Assert.IsType<ObjectResult>(result.Result).StatusCode);
    }

    // ---- Customer: Reply<Customer, CustomerError>, no status on the error, inline mapping ----

    [Fact]
    public void Customer_Get_Missing_IsMappedToNotFound_AndCarriesTheCustomerId()
    {
        var result = Create<CustomersController>().Get("C-999");

        var notFound = Assert.IsType<NotFoundObjectResult>(result.Result);
        var error = Assert.IsType<CustomerError>(notFound.Value);
        Assert.Equal("C-999", error.CustomerId);
        Assert.Contains("C-999", error.Message);
    }

    [Fact]
    public void Customer_Register_Duplicate_IsMappedToConflict()
    {
        var result = Create<CustomersController>().Register(new("Ann", "ann@example.com"));

        var conflict = Assert.IsType<ConflictObjectResult>(result.Result);
        Assert.Equal("C-001", Assert.IsType<CustomerError>(conflict.Value).CustomerId);
    }

    [Fact]
    public void Customer_Register_New_ReturnsOk()
    {
        var result = Create<CustomersController>().Register(new("Bob", "bob@example.com"));

        Assert.Equal("C-002", Assert.IsType<Customer>(Assert.IsType<OkObjectResult>(result.Result).Value).CustomerId);
    }

    // ---- Order: Reply<Order, Order>, success and failure share one shape ----

    [Fact]
    public void Order_Place_Valid_ReturnsSuccessfulOrder()
    {
        var result = Create<OrdersController>().Place(new("book", 2));

        var order = Assert.IsType<Order>(Assert.IsType<OkObjectResult>(result.Result).Value);
        Assert.True(order.OrderStatus);
        Assert.Equal(1000, order.OrderId);
    }

    [Fact]
    public void Order_Place_Invalid_ReturnsFailedOrderAsTheBody()
    {
        var result = Create<OrdersController>().Place(new("book", 0));

        var unprocessable = Assert.IsType<UnprocessableEntityObjectResult>(result.Result);
        var order = Assert.IsType<Order>(unprocessable.Value);
        Assert.False(order.OrderStatus);
        Assert.Equal("Quantity must be greater than zero", order.OrderMessage);
    }

    [Fact]
    public void Order_Cancel_Missing_ReturnsFailedOrderWithNotFound()
    {
        var result = Create<OrdersController>().Cancel(1);

        var order = Assert.IsType<Order>(Assert.IsType<NotFoundObjectResult>(result.Result).Value);
        Assert.False(order.OrderStatus);
    }

    // ---- Standard Reply<Todo>: Problem Details ----

    [Fact]
    public void Standard_Get_Missing_ReturnsProblemDetailsWithPayload()
    {
        var result = Create<StandardTodosController>().Get(5);

        var obj = Assert.IsType<ObjectResult>(result.Result);
        var problem = Assert.IsType<ProblemDetails>(obj.Value);
        Assert.Equal(404, problem.Status);
        Assert.Equal("ResourceNotFoundError", problem.Title);
        Assert.True(problem.Extensions.ContainsKey("payload"));
    }

    [Fact]
    public void Standard_Rename_Locked_ReturnsHttpErrorProblemDetails()
    {
        var result = Create<StandardTodosController>().Rename(2, "x");

        var obj = Assert.IsType<ObjectResult>(result.Result);
        var problem = Assert.IsType<ProblemDetails>(obj.Value);
        Assert.Equal(423, obj.StatusCode);
        Assert.Equal("Locked", problem.Title);
        Assert.Equal("Todo 2 is locked", problem.Detail);
    }

    // ---- Purchase: payload helper with three values, errors passed between methods ----

    [Fact]
    public void Purchase_Create_Valid_ReturnsTotal()
    {
        var result = Create<PurchasesController>().Create(new("C-001", "book", 2));

        Assert.Equal(25.00m, Assert.IsType<Purchase>(Assert.IsType<OkObjectResult>(result.Result).Value).Total);
    }

    [Fact]
    public void Purchase_Create_BadQuantity_CarriesFieldRejectedValueAndRule()
    {
        var result = Create<PurchasesController>().Create(new("C-001", "book", 99));

        var obj = Assert.IsType<ObjectResult>(result.Result);
        Assert.Equal(400, obj.StatusCode);
        var issue = Assert.IsType<PurchaseError>(obj.Value).Issue!;
        Assert.Equal("Quantity", issue.Field);
        Assert.Equal(99, issue.Rejected);
        Assert.Equal("must be between 1 and 10", issue.Rule);
    }

    [Fact]
    public void Purchase_Create_MissingCustomer_UsesMessageOnlyHelper()
    {
        var result = Create<PurchasesController>().Create(new("", "book", 1));

        var error = Assert.IsType<PurchaseError>(Assert.IsType<ObjectResult>(result.Result).Value);
        Assert.Equal(400, error.Status);
        Assert.Null(error.Issue);
    }

    [Fact]
    public void Purchase_Create_UnknownItem_ErrorFromPriceIsPassedOn()
    {
        var result = Create<PurchasesController>().Create(new("C-001", "car", 1));

        var obj = Assert.IsType<ObjectResult>(result.Result);
        Assert.Equal(404, obj.StatusCode);
        Assert.Equal("Item", Assert.IsType<PurchaseError>(obj.Value).Issue!.Field);
    }

    [Fact]
    public void Purchase_Get_Missing_Returns404()
    {
        var result = Create<PurchasesController>().Get(5);

        Assert.Equal(404, Assert.IsType<ObjectResult>(result.Result).StatusCode);
    }

    [Fact]
    public void Purchase_Create_OverStock_OrderErrorIsTranslatedToPurchaseError()
    {
        var result = Create<PurchasesController>().Create(new("C-001", "book", 6));

        var obj = Assert.IsType<ObjectResult>(result.Result);
        Assert.Equal(409, obj.StatusCode);
        var error = Assert.IsType<PurchaseError>(obj.Value);
        Assert.Equal("Only 5 x book in stock", error.Message);
        Assert.Equal(6, error.Issue!.Rejected);
    }

    [Fact]
    public void Purchase_Quote_BindAndMap_ReturnsTotal()
    {
        var result = Create<PurchasesController>().Quote(new("C-001", "pen", 4));

        Assert.Equal(4.80m, Assert.IsType<OkObjectResult>(result.Result).Value);
    }

    [Fact]
    public void Purchase_Quote_FirstFailureEndsTheChain()
    {
        var invalid = Create<PurchasesController>().Quote(new("C-001", "car", 99));
        var unknownItem = Create<PurchasesController>().Quote(new("C-001", "car", 1));

        Assert.Equal("Quantity", Assert.IsType<PurchaseError>(Assert.IsType<ObjectResult>(invalid.Result).Value).Issue!.Field);
        Assert.Equal("Item", Assert.IsType<PurchaseError>(Assert.IsType<ObjectResult>(unknownItem.Result).Value).Issue!.Field);
    }

    [Fact]
    public void Purchase_Summary_Match_ReturnsTextForBothOutcomes()
    {
        var controller = Create<PurchasesController>();
        controller.Create(new("C-001", "book", 2));

        Assert.Equal("Purchase 1: 2 x book = 25.00", Assert.IsType<OkObjectResult>(controller.Summary(1).Result).Value);
        Assert.Equal("Failed (404): Purchase 9 was not found", Assert.IsType<OkObjectResult>(controller.Summary(9).Result).Value);
    }

    [Fact]
    public void Purchase_Text_MapError_ReturnsStringErrorAsNotFound()
    {
        var result = Create<PurchasesController>().GetWithTextError(9);

        Assert.Equal("Purchase 9 was not found", Assert.IsType<NotFoundObjectResult>(result.Result).Value);
    }

    // ---- Manual way: IsFailure + StatusCode(...), no ToActionResult ----

    [Fact]
    public void Manual_Get_Missing_UsesTheErrorStatus()
    {
        var result = Create<ManualTodosController>().Get(999);

        var obj = Assert.IsType<ObjectResult>(result.Result);
        Assert.Equal(404, obj.StatusCode);
        Assert.IsType<TodoError>(obj.Value);
    }

    [Fact]
    public void Manual_Get_Existing_ReturnsTheValue()
    {
        var result = Create<ManualTodosController>().Get(1);

        Assert.Equal(1, result.Value!.Id);
    }
}
