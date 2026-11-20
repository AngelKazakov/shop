using Microsoft.EntityFrameworkCore;
using RandomShop.Areas.Admin.Models;
using RandomShop.Data;
using RandomShop.Data.Models;
using RandomShop.Models.Category;
using RandomShop.Models.Promotion;
using RandomShop.Models.Variation;
using RandomShop.Services.Images;

namespace RandomShop.Areas.Admin.Services.Product;

public class AdminProductService : IAdminProductService
{
    private readonly ShopContext context;
    private readonly IImageService imageService;

    public AdminProductService(ShopContext context, IImageService imageService)
    {
        this.context = context;
        this.imageService = imageService;
    }

    //:TODO This method is not call anywhere in the controller.!
    public async Task<IEnumerable<AdminProductListItemViewModel>> GetAllProductsAsync()
    {
        List<AdminProductListItemViewModel> products = await this.context.ProductItems
            .AsNoTracking()
            .Where(pi => !pi.isDeleted && !pi.Product.IsDeleted)
            .Select(pi => new AdminProductListItemViewModel
            {
                ProductItemId = pi.Id,
                ProductId = pi.ProductId,
                Name = pi.Product.Name,
                SKU = pi.SKU,
                CategoryName = pi.Product.ProductCategories
                    .Select(pc => pc.Category.Name)
                    .FirstOrDefault() ?? string.Empty,
                Price = pi.Price,
                DiscountedPrice = pi.DiscountedPrice,
                Quantity = pi.QuantityInStock,
                HasPromotion = pi.Product.ProductPromotions.Any(),
                CreatedOn = pi.CreatedOnDate,
            })
            .ToListAsync();

        return products;
    }

    public async Task<AdminProductListQueryModel> GetPagedAsync(AdminProductListQueryModel query)
    {
        query.Page = Math.Max(1, query.Page);
        query.PageSize = query.PageSize <= 0
            ? AdminProductListQueryModel.DefaultPageSize
            : Math.Min(query.PageSize, AdminProductListQueryModel.MaxPageSize);
        query.SortBy = string.IsNullOrWhiteSpace(query.SortBy) ? "Newest" : query.SortBy;
        query.StockFilter = string.IsNullOrWhiteSpace(query.StockFilter) ? "all" : query.StockFilter;
        query.PromotionFilter = string.IsNullOrWhiteSpace(query.PromotionFilter) ? "all" : query.PromotionFilter;

        IQueryable<ProductItem> productQuery = this.context.ProductItems
            .AsNoTracking()
            .Where(pi => !pi.isDeleted && !pi.Product.IsDeleted);

        if (!string.IsNullOrWhiteSpace(query.SearchTerm))
        {
            string searchTerm = query.SearchTerm.Trim();

            productQuery = productQuery.Where(pi =>
                pi.Product.Name.Contains(searchTerm) ||
                pi.SKU.Contains(searchTerm) ||
                pi.Product.ProductCategories.Any(pc => pc.Category.Name.Contains(searchTerm)));
        }

        if (query.CategoryId.HasValue)
        {
            int categoryId = query.CategoryId.Value;
            productQuery = productQuery.Where(pi =>
                pi.Product.ProductCategories.Any(pc => pc.CategoryId == categoryId));
        }

        if (query.PromotionId.HasValue)
        {
            int promotionId = query.PromotionId.Value;
            productQuery = productQuery.Where(pi =>
                pi.Product.ProductPromotions.Any(pp => pp.PromotionId == promotionId));
        }

        if (query.InStockOnly == true)
        {
            productQuery = productQuery.Where(pi => pi.QuantityInStock > 0);
        }

        productQuery = query.StockFilter.ToLowerInvariant() switch
        {
            "low" => productQuery.Where(pi => pi.QuantityInStock >= 0 && pi.QuantityInStock <= 5),
            "available" => productQuery.Where(pi => pi.QuantityInStock >= 6),
            "empty" => productQuery.Where(pi => pi.QuantityInStock == 0),
            _ => productQuery
        };

        productQuery = query.PromotionFilter.ToLowerInvariant() switch
        {
            "promo" => productQuery.Where(pi => pi.Product.ProductPromotions.Any()),
            "none" => productQuery.Where(pi => !pi.Product.ProductPromotions.Any()),
            _ => productQuery
        };

        productQuery = query.SortBy.ToLowerInvariant() switch
        {
            "oldest" => productQuery.OrderBy(pi => pi.CreatedOnDate),
            "name" => productQuery.OrderBy(pi => pi.Product.Name),
            "name_desc" => productQuery.OrderByDescending(pi => pi.Product.Name),
            "price_low" => productQuery.OrderBy(pi => pi.DiscountedPrice > 0 ? pi.DiscountedPrice : pi.Price),
            "price_high" =>
                productQuery.OrderByDescending(pi => pi.DiscountedPrice > 0 ? pi.DiscountedPrice : pi.Price),
            "stock_low" => productQuery.OrderBy(pi => pi.QuantityInStock),
            "stock_high" => productQuery.OrderByDescending(pi => pi.QuantityInStock),
            _ => productQuery.OrderByDescending(pi => pi.CreatedOnDate)
        };

        query.TotalItems = await productQuery.CountAsync();

        if (query.TotalItems > 0 && query.Page > query.TotalPages)
        {
            query.Page = query.TotalPages;
        }

        query.Items = await productQuery
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(pi => new AdminProductListItemViewModel
            {
                ProductItemId = pi.Id,
                ProductId = pi.ProductId,
                Name = pi.Product.Name,
                SKU = pi.SKU,
                CategoryName = pi.Product.ProductCategories
                    .Select(pc => pc.Category.Name)
                    .FirstOrDefault() ?? string.Empty,
                Price = pi.Price,
                DiscountedPrice = pi.DiscountedPrice,
                Quantity = pi.QuantityInStock,
                HasPromotion = pi.Product.ProductPromotions.Any(),
                CreatedOn = pi.CreatedOnDate,
            })
            .ToListAsync();

        return query;
    }

    public async Task<AdminProductDetailsViewModel?> GetDetailsAsync(int? id)
    {
        if (!id.HasValue || id.Value <= 0)
        {
            return null;
        }

        int productItemId = id.Value;

        AdminProductDetailsViewModel? modelDetails = await this.context.ProductItems
            .AsNoTracking()
            .Where(pi => pi.Id == productItemId && !pi.isDeleted && !pi.Product.IsDeleted)
            .Select(pi => new AdminProductDetailsViewModel
            {
                ProductItemId = pi.Id,
                ProductId = pi.ProductId,
                Name = pi.Product.Name,
                Description = pi.Product.Description,
                SKU = pi.SKU,
                Price = pi.Price,
                DiscountedPrice = pi.DiscountedPrice,
                QuantityInStock = pi.QuantityInStock,
                CategoryName = pi.Product.ProductCategories
                    .OrderBy(pc => pc.Category.Name)
                    .Select(pc => pc.Category.Name)
                    .FirstOrDefault() ?? string.Empty,
                PromotionName = pi.Product.ProductPromotions
                    .OrderBy(pp => pp.Promotion.Name)
                    .Select(pp => pp.Promotion.Name)
                    .FirstOrDefault(),
                CreatedOnDate = pi.CreatedOnDate
            })
            .FirstOrDefaultAsync();

        if (modelDetails == null)
        {
            return null;
        }

        modelDetails.Images = await this.imageService.CreateProductImageViewModelAsync(modelDetails.ProductId);

        return modelDetails;
    }

    public async Task<AdminEditProductFormModel?> GetEditFormAsync(int? productItemId)
    {
        if (!productItemId.HasValue || productItemId.Value <= 0)
        {
            return null;
        }

        int id = productItemId.Value;

        AdminEditProductFormModel? model = await this.GetBaseEditFormAsync(id);

        if (model == null)
        {
            return null;
        }

        await this.PopulateSelectedVariationDataAsync(model);
        await this.PopulateEditLookupsAsync(model);
        await this.PopulateExistingImagesAsync(model);

        return model;
    }

    public async Task<bool> UpdateAsync(AdminEditProductFormModel model)
    {
        ProductItem? productToUpdate = await this.context.ProductItems
            .Include(pi => pi.Product)
            .ThenInclude(p => p.ProductCategories)
            .Include(pi => pi.Product)
            .ThenInclude(p => p.ProductPromotions)
            .Include(pi => pi.ProductConfigurations)
            .Include(pi => pi.Product)
            .ThenInclude(p => p.ProductImages)
            .FirstOrDefaultAsync(pi => pi.Id == model.ProductItemId && !pi.isDeleted && !pi.Product.IsDeleted);

        if (productToUpdate == null)
        {
            return false;
        }

        await this.UpdateBasicProductData(productToUpdate, model);
        this.UpdateCategory(productToUpdate.Product, model.CategoryId);
        this.UpdatePromotion(productToUpdate.Product, model.PromotionId);
        this.UpdateProductVariationOptions(productToUpdate, model);

        this.DeleteRemovedImages(model);
        this.AddNewImages(productToUpdate.Product, model);

        await this.context.SaveChangesAsync();

        return true;
    }

    public async Task RebuildEditFormAsync(AdminEditProductFormModel model)
    {
        await this.PopulateEditLookupsAsync(model);
        await this.PopulateExistingImagesAsync(model);
    }

    public async Task<bool> DeleteAsync(int productItemId)
    {
        ProductItem? productForDeletion = await this.context.ProductItems
            .Include(x => x.Product)
            .FirstOrDefaultAsync(pi => pi.Id == productItemId);

        if (productForDeletion == null)
        {
            return false;
        }

        productForDeletion.isDeleted = true;
        productForDeletion.DeletedOnDate = DateTime.UtcNow;

        bool hasOtherActiveItems = await this.context.ProductItems
            .AnyAsync(pi =>
                pi.ProductId == productForDeletion.ProductId &&
                pi.Id != productForDeletion.Id &&
                !pi.isDeleted);

        if (!hasOtherActiveItems)
        {
            productForDeletion.Product.IsDeleted = true;
            productForDeletion.Product.DeletedOnDate = DateTime.UtcNow;
        }

        this.context.ProductItems.Update(productForDeletion);
        await this.context.SaveChangesAsync();

        return true;
    }

    public async Task<AdminProductDeleteResult> DeleteSelectedAsync(ICollection<int>? productItemIds)
    {
        var result = new AdminProductDeleteResult();

        if (productItemIds == null || productItemIds.Count == 0)
        {
            result.Errors.Add("No product items were selected for deletion.");
            return result;
        }

        List<int> distinctIds = productItemIds.Where(id => id > 0).Distinct().ToList();

        result.RequestedCount = distinctIds.Count;

        if (distinctIds.Count == 0)
        {
            result.Errors.Add("No valid product item IDs were selected.");
            return result;
        }

        foreach (var productItemId in distinctIds)
        {
            bool deleted = await this.DeleteAsync(productItemId);

            if (deleted)
            {
                result.DeletedCount++;
                result.DeletedIds.Add(productItemId);
            }
            else
            {
                result.SkippedCount++;
                result.SkippedIds.Add(productItemId);
            }
        }

        return result;
    }

    public async Task<AdminCreateProductFormModel> BuildCreateFormAsync(int? categoryId = null)
    {
        //TODO: Load dropdowns categories and variations with options.

        var model = new AdminCreateProductFormModel();

        var categoriesViewModel = this.context.Categories.AsNoTracking().Select(c => new CategoryViewModel()
        {
            Id = c.Id,
            Name = c.Name
        });

        model.Categories = await categoriesViewModel.ToListAsync();

        var promotionsViewModel = this.context.Promotions.AsNoTracking().Select(p => new PromotionViewModel()
        {
            Id = p.Id,
            Name = p.Name,
            Description = p.Description,
            DiscountRate = p.DiscountRate,
            StartDate = p.StartDate,
            EndDate = p.EndDate
        });

        model.Promotions = await promotionsViewModel.ToListAsync();

        var variationsAndOptions
            = this.context.Variations.AsNoTracking()
                .Where(v => !categoryId.HasValue || v.CategoryId == categoryId.Value)
                .Select(v => new VariationOptionViewModel()
                {
                    VariationId = v.Id,
                    VariationName = v.Name,
                    VariationOptions = v.VariationOptions
                        .OrderBy(vo => vo.Value)
                        .Select(vo => new VariationOptionFormViewModel()
                        {
                            VariationOptionId = vo.Id,
                            Value = vo.Value
                        })
                        .ToList()
                });

        model.VariationOptions = await variationsAndOptions.ToListAsync();

        return model;
    }

    public async Task<int> CreateAsync(AdminCreateProductFormModel model)
    {
        await using var transaction = await this.context.Database.BeginTransactionAsync();

        Data.Models.Product newProduct = await this.CreateProduct(model);

        await this.context.SaveChangesAsync();

        ProductItem newProductItem = await this.CreateProductItem(model, newProduct);

        await this.AddCategory(newProduct, model.CategoryId);

        await this.AddPromotion(newProduct, model.PromotionId);

        await this.AddVariationConfigurations(newProductItem, model.SelectedVariationOptionIds);

        ICollection<ProductImage> newProductImages = this.imageService.CreateProductImages(model.Images, newProduct.Id);

        newProduct.ProductImages = newProductImages;

        try
        {
            await this.context.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch
        {
            foreach (ProductImage image in newProductImages)
            {
                try
                {
                    File.Delete(image.FullPath);
                }
                catch (Exception cleanupError) when (cleanupError is IOException or UnauthorizedAccessException)
                {
                    System.Diagnostics.Trace.TraceError(
                        $"Failed to clean up product image '{image.FullPath}': {cleanupError}");
                }
            }

            throw;
        }

        return newProductItem.Id;
    }

    private async Task AddCategory(Data.Models.Product product, int categoryId)
    {
        await this.context.ProductCategories.AddAsync(new ProductCategory()
        {
            CategoryId = categoryId,
            ProductId = product.Id
        });
    }

    private async Task AddVariationConfigurations(ProductItem productItem, List<int> selectedVariationOptionIds)
    {
        foreach (var variationOptionId in selectedVariationOptionIds.Distinct())
        {
            await this.context.ProductConfigurations.AddAsync(new ProductConfiguration()
            {
                VariationOptionId = variationOptionId,
                ProductItem = productItem
            });
        }
    }

    private async Task AddPromotion(Data.Models.Product product, int? promotionId)
    {
        if (promotionId.HasValue && promotionId.Value > 0)
        {
            await this.context.ProductPromotions.AddAsync(new ProductPromotion()
            {
                PromotionId = promotionId.Value,
                ProductId = product.Id
            });
        }
    }

    private async Task<Data.Models.Product> CreateProduct(AdminCreateProductFormModel model)
    {
        Data.Models.Product newProduct = new Data.Models.Product()
        {
            Name = model.Name,
            Description = model.Description,
            CreatedOnDate = DateTime.Now
        };

        await this.context.Products.AddAsync(newProduct);

        return newProduct;
    }

    private async Task<ProductItem> CreateProductItem(AdminCreateProductFormModel model, Data.Models.Product newProduct)
    {
        ProductItem newProductItem = new ProductItem()
        {
            Price = model.Price,
            DiscountedPrice = model.PromotionId.HasValue && model.PromotionId.Value > 0
                ? await this.ApplyPromotionAsync(model.PromotionId.Value, model.Price)
                : 0,
            SKU = model.SKU,
            QuantityInStock = model.QuantityInStock,
            Product = newProduct,
            CreatedOnDate = DateTime.Now,
        };

        await this.context.ProductItems.AddAsync(newProductItem);

        return newProductItem;
    }

    private async Task UpdateBasicProductData(ProductItem productItem, AdminEditProductFormModel model)
    {
        productItem.Product.Name = model.Name;
        productItem.Product.Description = model.Description;

        productItem.SKU = model.SKU;
        productItem.QuantityInStock = model.QuantityInStock;
        productItem.Price = model.Price;
        productItem.DiscountedPrice = model.PromotionId.HasValue && model.PromotionId.Value > 0
            ? await this.ApplyPromotionAsync(model.PromotionId.Value, model.Price)
            : 0;
    }

    private void UpdateCategory(Data.Models.Product product, int categoryId)
    {
        product.ProductCategories.Clear();

        product.ProductCategories.Add(new ProductCategory()
        {
            CategoryId = categoryId,
            ProductId = product.Id
        });
    }

    private async Task<decimal> ApplyPromotionAsync(int promotionId, decimal productPrice)
    {
        int? promotionDiscountRate = await this.context.Promotions
            .AsNoTracking()
            .Where(p => p.Id == promotionId)
            .Select(p => (int?)p.DiscountRate)
            .FirstOrDefaultAsync();

        if (!promotionDiscountRate.HasValue || promotionDiscountRate.Value <= 0)
        {
            return 0;
        }

        decimal discountRate = promotionDiscountRate.Value / 100m;
        decimal discountedPrice = productPrice * (1 - discountRate);

        return Math.Round(discountedPrice, 2);
    }

    private void UpdatePromotion(Data.Models.Product product, int? promotionId)
    {
        product.ProductPromotions.Clear();

        if (promotionId.HasValue && promotionId.Value > 0)
        {
            product.ProductPromotions.Add(new ProductPromotion()
            {
                PromotionId = promotionId.Value,
                ProductId = product.Id
            });
        }
    }

    private void UpdateProductVariationOptions(ProductItem productItem, AdminEditProductFormModel model)
    {
        List<int> selectedVariationOptionIds = model.SelectedVariationOptions
            .Values
            .Where(id => id.HasValue && id.Value > 0)
            .Select(id => id.GetValueOrDefault())
            .Distinct()
            .ToList();

        if (selectedVariationOptionIds.Count == 0 && model.SelectedVariationOptionIds.Count > 0)
        {
            selectedVariationOptionIds = model.SelectedVariationOptionIds
                .Where(id => id > 0)
                .Distinct()
                .ToList();
        }

        HashSet<int> selectedVariationOptionIdSet = selectedVariationOptionIds.ToHashSet();
        List<ProductConfiguration> existingProductConfigurations = productItem.ProductConfigurations.ToList();

        List<ProductConfiguration> productConfigurationsToRemove = existingProductConfigurations
            .Where(pc => !selectedVariationOptionIdSet.Contains(pc.VariationOptionId))
            .ToList();

        this.context.ProductConfigurations.RemoveRange(productConfigurationsToRemove);

        HashSet<int> existingVariationOptionIds = existingProductConfigurations
            .Select(pc => pc.VariationOptionId)
            .ToHashSet();

        foreach (int variationOptionId in selectedVariationOptionIdSet)
        {
            if (existingVariationOptionIds.Contains(variationOptionId))
            {
                continue;
            }

            productItem.ProductConfigurations.Add(new ProductConfiguration
            {
                ProductItemId = productItem.Id,
                VariationOptionId = variationOptionId
            });
        }
    }

    private void DeleteRemovedImages(AdminEditProductFormModel model)
    {
        if (model.RemovedImageIds == null || model.RemovedImageIds.Count == 0)
        {
            return;
        }

        this.imageService.DeleteProductImages(model.RemovedImageIds, model.ProductId);
    }

    private void AddNewImages(Data.Models.Product product, AdminEditProductFormModel model)
    {
        if (model.NewImages == null || model.NewImages.Count == 0)
        {
            return;
        }

        ICollection<ProductImage> newProductImages = this.imageService.CreateProductImages(model.NewImages, product.Id);

        foreach (ProductImage image in newProductImages)
        {
            product.ProductImages.Add(image);
        }
    }

    private async Task<AdminEditProductFormModel?> GetBaseEditFormAsync(int productItemId)
    {
        return await this.context.ProductItems
            .AsNoTracking()
            .Where(pi => pi.Id == productItemId && !pi.isDeleted && !pi.Product.IsDeleted)
            .Select(pi => new AdminEditProductFormModel
            {
                ProductItemId = pi.Id,
                ProductId = pi.ProductId,
                Name = pi.Product.Name,
                Description = pi.Product.Description,
                SKU = pi.SKU,
                QuantityInStock = pi.QuantityInStock,
                Price = pi.Price,
                DiscountedPrice = pi.DiscountedPrice,
                CategoryId = pi.Product.ProductCategories
                    .Select(pc => pc.CategoryId)
                    .FirstOrDefault(),
                PromotionId = pi.Product.ProductPromotions
                    .Select(pp => (int?)pp.PromotionId)
                    .FirstOrDefault(),
                SelectedVariationOptionIds = pi.ProductConfigurations
                    .Select(pc => pc.VariationOptionId)
                    .ToList()
            })
            .FirstOrDefaultAsync();
    }

    private async Task PopulateSelectedVariationDataAsync(AdminEditProductFormModel model)
    {
        var selectedVariationOptions = await this.context.ProductConfigurations
            .AsNoTracking()
            .Where(pc => pc.ProductItemId == model.ProductItemId)
            .Select(pc => new
            {
                pc.VariationOption.VariationId,
                VariationName = pc.VariationOption.Variation.Name,
                pc.VariationOptionId,
                OptionValue = pc.VariationOption.Value
            })
            .ToListAsync();

        model.SelectedVariationOptions = selectedVariationOptions
            .GroupBy(vo => vo.VariationId)
            .ToDictionary(group => group.Key, group => (int?)group.First().VariationOptionId);

        model.ExistingVariationOptions = selectedVariationOptions
            .GroupBy(vo => vo.VariationName)
            .ToDictionary(group => group.Key, group => group.Select(vo => vo.OptionValue).ToList());
    }

    private async Task PopulateEditLookupsAsync(AdminEditProductFormModel model)
    {
        model.Categories = await this.context.Categories
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new RandomShop.Models.Category.CategoryViewModel
            {
                Id = c.Id,
                Name = c.Name
            })
            .ToListAsync();

        model.Promotions = await this.context.Promotions
            .AsNoTracking()
            .OrderBy(p => p.Name)
            .Select(p => new RandomShop.Models.Promotion.PromotionViewModel
            {
                Id = p.Id,
                Name = p.Name,
                Description = p.Description,
                DiscountRate = p.DiscountRate,
                StartDate = p.StartDate,
                EndDate = p.EndDate
            })
            .ToListAsync();

        List<int> selectedVariationIds = model.SelectedVariationOptions.Keys.ToList();

        model.AllVariationOptions = await this.context.Variations
            .AsNoTracking()
            .Where(v => v.CategoryId == model.CategoryId || selectedVariationIds.Contains(v.Id))
            .OrderBy(v => v.Name)
            .Select(v => new RandomShop.Models.Variation.VariationOptionViewModel
            {
                VariationId = v.Id,
                VariationName = v.Name,
                VariationOptions = v.VariationOptions
                    .OrderBy(vo => vo.Value)
                    .Select(vo => new RandomShop.Models.Variation.VariationOptionFormViewModel
                    {
                        VariationOptionId = vo.Id,
                        Value = vo.Value
                    })
                    .ToList()
            })
            .ToListAsync();
    }

    private async Task PopulateExistingImagesAsync(AdminEditProductFormModel model)
    {
        model.ExistingImages =
            await this.imageService.CreateProductImageViewModelAsync(model.ProductId);
    }
}