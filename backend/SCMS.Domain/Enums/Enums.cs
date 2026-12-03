namespace SCMS.Domain.Enums;

public enum CustomerType { Individual, Retailer, Wholesaler, Organization }
public enum SupplierType { Individual, Company, Manufacturer, Wholesaler, Distributor }
public enum CustomerStatus { Active, Inactive, Blocked }
public enum ProductStatus { Active, Inactive, Discontinued }
public enum UnitOfMeasure { Piece, Kilogram, Gram, Liter, Milliliter, Box, Packet, Carton, Meter, Other }
public enum SaleStatus { Draft, Completed, Cancelled, Returned }
public enum PaymentStatus { Unpaid, PartiallyPaid, Paid, Refunded }
public enum PaymentMethod { Cash, BankTransfer, CbeBirr, Telebirr, Credit, Other }
public enum TransactionType { CustomerPayment, SupplierPayment, Refund, Expense, Income }
public enum PurchaseStatus { Draft, Pending, Approved, PartiallyReceived, Received, Cancelled }
public enum InventoryTransactionType { StockIn, StockOut, Adjustment, Transfer, Sale, Purchase, Return }
public enum ReturnStatus { Draft, Pending, PendingApproval, Approved, Rejected, PartiallyProcessed, Completed, Cancelled }
public enum ReturnCondition { Restockable, Damaged, Defective, Expired, RequiresInspection, Other }
public enum RestockDecision { Restock, DoNotRestock, PendingInspection }
public enum ExpenseCategory { Rent, Salary, Utilities, Transport, Marketing, Maintenance, Supplies, Other }
public enum ExpenseStatus { Draft, Pending, Approved, Rejected, Paid, Cancelled }
public enum BranchStatus { Active, Inactive }
public enum BusinessStatus { Pending = 0, Active = 1, Rejected = 2 }
