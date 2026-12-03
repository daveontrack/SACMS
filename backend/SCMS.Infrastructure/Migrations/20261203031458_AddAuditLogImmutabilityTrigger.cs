using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SCMS.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddAuditLogImmutabilityTrigger : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
                CREATE OR REPLACE FUNCTION prevent_auditlog_update_delete()
                RETURNS trigger AS $$
                BEGIN
                    RAISE EXCEPTION 'AuditLog records are immutable';
                END;
                $$ LANGUAGE plpgsql;
                DROP TRIGGER IF EXISTS auditlog_immutable ON ""AuditLogs"";
                CREATE TRIGGER auditlog_immutable
                BEFORE UPDATE OR DELETE ON ""AuditLogs""
                FOR EACH ROW EXECUTE FUNCTION prevent_auditlog_update_delete();
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"DROP TRIGGER IF EXISTS auditlog_immutable ON ""AuditLogs""; DROP FUNCTION IF EXISTS prevent_auditlog_update_delete();");
        }
    }
}
