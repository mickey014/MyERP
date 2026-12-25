using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.Commands.Products;
using MyERP.Application.Common;
using MyERP.Domain.Entities;
using MyERP.Domain.Exceptions;
using MyERP.Domain.RepositoryInterface;
using MyERP.Domain.Services;

namespace MyERP.Application.CommandHandlers
{
    /// <summary>
    /// Every Product command in one class, one Handle method per command.
    /// The Product entity and ProductDomainService decide whether a change is
    /// allowed; the repository saves once.
    /// </summary>
    public sealed class ProductCommandHandlers(
        IProductRepository products,
        ProductDomainService productRules)
        : ICommandHandler<CreateProductCommand>,
          ICommandHandler<UpdateProductCommand>,
          ICommandHandler<DeactivateProductCommand>,
          ICommandHandler<ActivateProductCommand>
    {
        public async Task<Result> Handle(
            CreateProductCommand command,
            CancellationToken cancellationToken)
        {
            var request = command.Request;

            try
            {
                var product = Product.Create(
                    request.SKU,
                    request.Barcode,
                    request.Name,
                    request.CategoryID,
                    request.Description,
                    request.CostPrice,
                    request.SellingPrice,
                    request.ReorderLevel,
                    request.IsActive);

                await productRules.EnsureSkuIsAvailableAsync(
                    product.SKU,
                    cancellationToken: cancellationToken);

                await productRules.EnsureBarcodeIsAvailableAsync(
                    product.Barcode,
                    cancellationToken: cancellationToken);

                await productRules.EnsureCategoryExistsAsync(
                    product.CategoryID,
                    cancellationToken);

                // Every product gets a stock row from day one, so the Inventory
                // screen never has to special-case a product with no stock row.
                product.Inventory = Inventory.CreateFor(product);

                await products.AddAsync(product);
                await products.CommitAsync();

                return Result.Success();
            }
            catch (DomainException exception)
            {
                return Result.Failure(exception);
            }
        }

        public async Task<Result> Handle(
            UpdateProductCommand command,
            CancellationToken cancellationToken)
        {
            var product = await products.GetByIdAsync(command.ProductId);
            if (product is null)
            {
                return Result.NotFound("Product not found.");
            }

            var request = command.Request;

            try
            {
                product.Update(
                    request.SKU,
                    request.Barcode,
                    request.Name,
                    request.CategoryID,
                    request.Description,
                    request.CostPrice,
                    request.SellingPrice,
                    request.ReorderLevel,
                    request.IsActive);

                await productRules.EnsureSkuIsAvailableAsync(
                    product.SKU,
                    product.ProductID,
                    cancellationToken);

                await productRules.EnsureBarcodeIsAvailableAsync(
                    product.Barcode,
                    product.ProductID,
                    cancellationToken);

                await productRules.EnsureCategoryExistsAsync(
                    product.CategoryID,
                    cancellationToken);

                await products.UpdateAsync(product);
                await products.CommitAsync();

                return Result.Success();
            }
            catch (DomainException exception)
            {
                return Result.Failure(exception);
            }
        }

        public async Task<Result> Handle(
            DeactivateProductCommand command,
            CancellationToken cancellationToken)
        {
            var product = await products.GetByIdAsync(command.ProductId);
            if (product is null)
            {
                return Result.NotFound("Product not found.");
            }

            product.Deactivate();
            await products.UpdateAsync(product);
            await products.CommitAsync();

            return Result.Success();
        }

        public async Task<Result> Handle(
            ActivateProductCommand command,
            CancellationToken cancellationToken)
        {
            var product = await products.GetByIdAsync(command.ProductId);
            if (product is null)
            {
                return Result.NotFound("Product not found.");
            }

            product.Activate();
            await products.UpdateAsync(product);
            await products.CommitAsync();

            return Result.Success();
        }
    }
}
