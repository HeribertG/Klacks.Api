using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Klacks.Api.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddKlaraPayrollConnector : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "klara_send_run",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    start_date = table.Column<DateOnly>(type: "date", nullable: false),
                    end_date = table.Column<DateOnly>(type: "date", nullable: false),
                    state = table.Column<int>(type: "integer", nullable: false),
                    requested_by = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    previewed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    sent_by = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    send_started_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    finished_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    plan_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    source_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    planned_lines_json = table.Column<string>(type: "jsonb", nullable: false),
                    planned_line_count = table.Column<int>(type: "integer", nullable: false),
                    sent_count = table.Column<int>(type: "integer", nullable: false),
                    rejected_count = table.Column<int>(type: "integer", nullable: false),
                    uncertain_count = table.Column<int>(type: "integer", nullable: false),
                    not_attempted_count = table.Column<int>(type: "integer", nullable: false),
                    create_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    current_user_created = table.Column<string>(type: "text", nullable: true),
                    current_user_deleted = table.Column<string>(type: "text", nullable: true),
                    current_user_updated = table.Column<string>(type: "text", nullable: true),
                    deleted_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false),
                    update_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_klara_send_run", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "klara_send_ledger_entry",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    run_id = table.Column<Guid>(type: "uuid", nullable: false),
                    client_id = table.Column<Guid>(type: "uuid", nullable: false),
                    period_start = table.Column<DateOnly>(type: "date", nullable: false),
                    period_end = table.Column<DateOnly>(type: "date", nullable: false),
                    month = table.Column<DateOnly>(type: "date", nullable: false),
                    klacks_sources = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                    klara_code = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    unit = table.Column<int>(type: "integer", nullable: false),
                    quantity = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    klara_employee_id = table.Column<long>(type: "bigint", nullable: false),
                    klara_contract_id = table.Column<long>(type: "bigint", nullable: true),
                    klara_payslip_id = table.Column<long>(type: "bigint", nullable: true),
                    klara_item_id = table.Column<long>(type: "bigint", nullable: true),
                    state = table.Column<int>(type: "integer", nullable: false),
                    http_status = table.Column<int>(type: "integer", nullable: true),
                    klara_error_uuid = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    klara_error_message = table.Column<string>(type: "character varying(1024)", maxLength: 1024, nullable: true),
                    content_hash = table.Column<string>(type: "char(64)", maxLength: 64, nullable: false),
                    remark = table.Column<string>(type: "character varying(1024)", maxLength: 1024, nullable: false),
                    sent_by = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    attempted_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    resolved_by = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    resolved_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    resolution_note = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    create_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    current_user_created = table.Column<string>(type: "text", nullable: true),
                    current_user_deleted = table.Column<string>(type: "text", nullable: true),
                    current_user_updated = table.Column<string>(type: "text", nullable: true),
                    deleted_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false),
                    update_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_klara_send_ledger_entry", x => x.id);
                    table.ForeignKey(
                        name: "fk_klara_send_ledger_entry_klara_send_run_run_id",
                        column: x => x.run_id,
                        principalTable: "klara_send_run",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_klara_send_ledger_entry_client_id_month_klara_code",
                table: "klara_send_ledger_entry",
                columns: new[] { "client_id", "month", "klara_code" },
                unique: true,
                filter: "\"is_deleted\" = false AND \"state\" IN (0, 1, 3, 4)");

            migrationBuilder.CreateIndex(
                name: "ix_klara_send_ledger_entry_run_id",
                table: "klara_send_ledger_entry",
                column: "run_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "klara_send_ledger_entry");

            migrationBuilder.DropTable(
                name: "klara_send_run");
        }
    }
}
