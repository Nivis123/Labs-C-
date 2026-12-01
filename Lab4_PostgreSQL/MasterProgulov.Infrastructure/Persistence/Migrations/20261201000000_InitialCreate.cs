using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MasterProgulov.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "semester_sessions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    target_days = table.Column<int>(type: "integer", nullable: false),
                    days_processed = table.Column<int>(type: "integer", nullable: false),
                    total_pleasure = table.Column<int>(type: "integer", nullable: false),
                    is_eliminated = table.Column<bool>(type: "boolean", nullable: false),
                    status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_semester_sessions", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "simulation_days",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    session_id = table.Column<Guid>(type: "uuid", nullable: false),
                    day_number = table.Column<int>(type: "integer", nullable: false),
                    pleasure_gained = table.Column<int>(type: "integer", nullable: false),
                    total_pleasure = table.Column<int>(type: "integer", nullable: false),
                    average_pleasure = table.Column<double>(type: "double precision", nullable: false),
                    eliminated = table.Column<bool>(type: "boolean", nullable: false),
                    processed_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_simulation_days", x => x.id);
                    table.ForeignKey(
                        name: "FK_simulation_days_semester_sessions_session_id",
                        column: x => x.session_id,
                        principalTable: "semester_sessions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "teacher_rules",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    session_id = table.Column<Guid>(type: "uuid", nullable: false),
                    subject = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    rule_kind = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    subject_a = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    subject_b = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_teacher_rules", x => x.id);
                    table.ForeignKey(
                        name: "FK_teacher_rules_semester_sessions_session_id",
                        column: x => x.session_id,
                        principalTable: "semester_sessions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "day_subject_outcomes",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    simulation_day_id = table.Column<Guid>(type: "uuid", nullable: false),
                    subject = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    was_asked = table.Column<bool>(type: "boolean", nullable: false),
                    student_attended = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_day_subject_outcomes", x => x.id);
                    table.ForeignKey(
                        name: "FK_day_subject_outcomes_simulation_days_simulation_day_id",
                        column: x => x.simulation_day_id,
                        principalTable: "simulation_days",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ux_day_subject_outcomes_day_subject",
                table: "day_subject_outcomes",
                columns: new[] { "simulation_day_id", "subject" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_semester_sessions_status",
                table: "semester_sessions",
                column: "status");

            migrationBuilder.CreateIndex(
                name: "ux_simulation_days_session_day",
                table: "simulation_days",
                columns: new[] { "session_id", "day_number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_teacher_rules_session_subject",
                table: "teacher_rules",
                columns: new[] { "session_id", "subject" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "day_subject_outcomes");

            migrationBuilder.DropTable(
                name: "teacher_rules");

            migrationBuilder.DropTable(
                name: "simulation_days");

            migrationBuilder.DropTable(
                name: "semester_sessions");
        }
    }
}
