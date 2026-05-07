# Legacy Page Reuse Map

This document records how the root-level exported HTML folders were absorbed into the consolidated ASP.NET Core MVC application.

## Public Storefront

| Legacy export | MVC destination |
| --- | --- |
| `homepage_mhk_surginova` | `HomeController.Index` -> `/` |
| `dental_instruments_category_mhk_surginova` | `CategoriesController.Details("Dental")` -> `/Categories/Dental` |
| `general_surgery_instruments_mhk_surginova` | `CategoriesController.Details("General")` -> `/Categories/General` |
| `orthopedic_instruments_category_mhk_surginova` | `CategoriesController.Details("Orthopedic")` -> `/Categories/Orthopedic` |
| `veterinary_orthopedic_instruments_mhk_surginova` | `CategoriesController.Details("Veterinary")` -> `/Categories/Veterinary` |
| `orthopedic_equipment_catalog` | `CategoriesController.Details("Orthopedic")` and `/Products?Category=Orthopedic` |
| `orthopedic_equipment_catalog_page_2` | Consolidated into the same orthopedic category/catalog flow |
| `orthopedic_equipment_catalog_page_3_1` | Consolidated into the same orthopedic category/catalog flow |
| `orthopedic_equipment_catalog_page_3_2` | Consolidated into the same orthopedic category/catalog flow |
| `shopping_cart_mhk_surginova` | `CartController.Index` -> `/Cart` |
| `secure_checkout_mhk_surginova` | `CheckoutController.Index` -> `/Checkout` |
| `order_tracking_mhk_surginova` | `OrderController.Tracking` -> `/Order/Tracking` |
| `user_dashboard_mhk_surginova` | `AccountController.Dashboard` and `AccountController.Orders` |
| `product_detail_extraction_forceps_151_mhk_surginova` | `ProductsController.Details("extraction-forceps-151")` |
| `product_detail_mayo_hegar_needle_holder_mhk_surginova` | `ProductsController.Details("mayo-hegar-needle-holder")` |
| `product_detail_surgishield_xl` | `ProductsController.Details("surgishield-xl")` |
| `product_detail_titanium_locking_plate_mhk_surginova` | `ProductsController.Details("titanium-multi-angle-locking-plate")` |
| `product_detail_vet_plate_lcp_system_mhk_surginova` | `ProductsController.Details("vet-plate-lcp-system")` |

## Admin Area

| Legacy export | MVC destination |
| --- | --- |
| `admin_dashboard_main_overview` | `Areas/Admin/Controllers/DashboardController` -> `/admin` |
| `admin_analytics_dashboard_mhk_surginova` | `Areas/Admin/Controllers/AnalyticsController` -> `/admin/analytics` |
| `analytics_dashboard_mhk_surginova` | `Areas/Admin/Controllers/AnalyticsController` -> `/admin/analytics` |
| `admin_profile_settings_surgical_ledger` | `Areas/Admin/Controllers/ProfileController` -> `/admin/profile` |
| `category_management_admin_panel` | `Areas/Admin/Controllers/CategoriesController` -> `/admin/categories` |
| `edit_category_admin_panel` | `Areas/Admin/Controllers/CategoriesController` editor state -> `/admin/categories?editId={id}` |
| `product_management_admin_ledger` | `Areas/Admin/Controllers/ProductsController` -> `/admin/products` |
| `product_management_ledger_admin_panel` | `Areas/Admin/Controllers/ProductsController` -> `/admin/products` |
| `product_details_admin_view` | `Areas/Admin/Controllers/ProductsController.Edit` -> `/admin/products/edit/{id}` |
| `add_edit_product_admin_panel` | `Areas/Admin/Controllers/ProductsController.Edit` -> `/admin/products/edit/{id?}` |
| `order_management_admin_ledger` | `Areas/Admin/Controllers/OrdersController` -> `/admin/orders` |
| `returns_refunds_management_admin_panel` | `Areas/Admin/Controllers/ReturnsController` -> `/admin/returns` |
| `inventory_stock_tracking_admin_panel` | `Areas/Admin/Controllers/InventoryController` -> `/admin/inventory` |
| `procurement_services_mhk_surginova` | `Areas/Admin/Controllers/ProcurementController` -> `/admin/procurement` |
| `sterilization_standards_mhk_surginova` | `Areas/Admin/Controllers/SterilizationController` -> `/admin/sterilization` |
| `global_logistics_mhk_surginova` | `Areas/Admin/Controllers/LogisticsController` -> `/admin/logistics` |

## Design Reference

| Legacy source | MVC destination |
| --- | --- |
| `surgical_precision/DESIGN.md` | `Docs/DesignSystem.md` |

## Consolidation Notes

- The four orthopedic catalog exports were merged into one orthopedic category route and one searchable products experience.
- Static product detail exports now render through one shared dynamic product-detail template backed by seeded product records.
- Product management exports were merged into a single admin products list plus a shared add/edit workflow.
- Category CRUD exports were merged into one admin categories screen with inline editor state.
- System QA routes were added under `/system/page-map` and `/system/validation` and protected behind admin authentication.
