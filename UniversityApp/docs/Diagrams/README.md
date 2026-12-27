# UniversityManager diagrams

This directory contains Mermaid source diagrams for the implemented UniversityManager MVC application. The `.mmd` files can be included in the project report or rendered by Mermaid-compatible tooling.

| File | What it represents | Implementation limitations and assumptions |
|---|---|---|
| `use-case.mmd` | Student, Instructor, Admin and Department Head interactions. Ordinary Staff is shown as a non-login organizational record. | Department Head uses the Admin portal because administrative controllers authorize `Admin`. Current staff account code incorrectly maps Staff role ID 3 to `Admin`; that mismatch is called out rather than shown as compliant behavior. |
| `activity-student-enrollment.mmd` | Student portal flow and SQL validation for course enrollment. | `pr_Enrollments_Add` exists in two SQL scripts. Deployment version and enrollment-window behavior need confirmation. |
| `activity-student-registration.mmd` | Student record creation followed by Identity account and role creation. | University DB and Identity operations are separate; failures can leave partial records/accounts. Initial password is the national ID in current code. |
| `sequence-student-enrollment.mmd` | MVC, repository and SQL Server interactions for student enrollment. | StudentId comes from the authenticated user. Enrollment rules are enforced by the deployed stored procedure, not all in the controller. |
| `sequence-grade-submission.mmd` | Instructor grade submission and ownership verification. | Instructor controller and repository verify the user StaffId owns the offering; `pr_Grade_Add` enforces database grade constraints. |
| `class-diagram.mmd` | Main application and page model relationships. | University data models shown are view models / DTOs, not EF entities. The repository uses direct SQL access; Identity entities are persisted by EF Core. |
| `enrollment-state.mmd` | Persisted enrollment lifecycle that can be inferred from enrollment rows, optional grade and deletion. | No explicit status column or waitlist states exist. Deletion removes the enrollment; the newer enrollment-window procedure also deletes its grade. |
| `architecture.mmd` | MVC, Identity, repository, SQL Server and persistence paths. | App configuration has distinct connection-string keys for UniversityRepository and Identity. Whether they point to separate physical databases/servers depends on deployment settings and is not asserted here. |

## Role policy discrepancy

The requested university policy distinguishes `Staff_Roles` (organizational positions: instructor ID 1, Department Head ID 2, Ordinary Staff ID 3) from ASP.NET Core Identity roles. However, the current `StaffController` maps role IDs 2 **and 3** to Identity `Admin` during staff registration/account creation and synchronization. This means Ordinary Staff can currently receive a privileged account, contrary to the intended policy. Also, department head database updates and Identity role synchronization are not a single atomic operation. These diagrams document the target actor distinctions and flag these implementation gaps; they do not claim those corrections are implemented.

Other items to verify against deployment include which duplicate `pr_Enrollments_Add` / `pr_Enrollments_Remove` definitions were applied, enrollment and withdrawal-window semantics, connection-string targets, and generated Identity/database schema state.
