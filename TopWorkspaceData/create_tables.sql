CREATE TABLE "Departments" (
    "DepartmentId" INTEGER NOT NULL CONSTRAINT "PK_Departments" PRIMARY KEY AUTOINCREMENT,
    "Name" TEXT NOT NULL,
    "Description" TEXT NULL
);


CREATE TABLE "Positions" (
    "PositionId" INTEGER NOT NULL CONSTRAINT "PK_Positions" PRIMARY KEY AUTOINCREMENT,
    "Name" TEXT NOT NULL
);


CREATE TABLE "Roles" (
    "RoleId" INTEGER NOT NULL CONSTRAINT "PK_Roles" PRIMARY KEY AUTOINCREMENT,
    "Name" TEXT NOT NULL,
    "Description" TEXT NULL
);


CREATE TABLE "Teams" (
    "TeamId" INTEGER NOT NULL CONSTRAINT "PK_Teams" PRIMARY KEY AUTOINCREMENT,
    "Name" TEXT NOT NULL,
    "Description" TEXT NULL,
    "CreatedAt" TEXT NOT NULL DEFAULT (CURRENT_TIMESTAMP)
);


CREATE TABLE "Users" (
    "UserId" INTEGER NOT NULL CONSTRAINT "PK_Users" PRIMARY KEY AUTOINCREMENT,
    "Login" TEXT NOT NULL,
    "PasswordHash" BLOB NOT NULL,
    "PasswordSalt" BLOB NOT NULL,
    "FullName" TEXT NOT NULL,
    "Status" INTEGER NOT NULL DEFAULT 1,
    "Email" TEXT NOT NULL,
    "Phone" TEXT NULL,
    "DepartmentId" INTEGER NULL,
    "PositionId" INTEGER NULL,
    "CreatedAt" TEXT NOT NULL DEFAULT (CURRENT_TIMESTAMP),
    CONSTRAINT "CK_Users_Email" CHECK ("Email" LIKE '%_@_%._%'),
    CONSTRAINT "CK_Users_Login" CHECK (length("Login") >= 3),
    CONSTRAINT "CK_Users_Status" CHECK ("Status" IN (1, 2)),
    CONSTRAINT "FK_Users_Departments_DepartmentId" FOREIGN KEY ("DepartmentId") REFERENCES "Departments" ("DepartmentId") ON DELETE RESTRICT,
    CONSTRAINT "FK_Users_Positions_PositionId" FOREIGN KEY ("PositionId") REFERENCES "Positions" ("PositionId") ON DELETE RESTRICT
);


CREATE TABLE "TeamMembers" (
    "TeamId" INTEGER NOT NULL,
    "UserId" INTEGER NOT NULL,
    "TeamRole" TEXT NULL,
    "JoinedAt" TEXT NOT NULL DEFAULT (CURRENT_TIMESTAMP),
    CONSTRAINT "PK_TeamMembers" PRIMARY KEY ("TeamId", "UserId"),
    CONSTRAINT "FK_TeamMembers_Teams_TeamId" FOREIGN KEY ("TeamId") REFERENCES "Teams" ("TeamId") ON DELETE CASCADE,
    CONSTRAINT "FK_TeamMembers_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("UserId") ON DELETE CASCADE
);


CREATE TABLE "UserPhotos" (
    "UserId" INTEGER NOT NULL CONSTRAINT "PK_UserPhotos" PRIMARY KEY,
    "ContentType" TEXT NOT NULL,
    "Data" BLOB NOT NULL,
    "UpdatedAt" TEXT NOT NULL DEFAULT (CURRENT_TIMESTAMP),
    CONSTRAINT "FK_UserPhotos_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("UserId") ON DELETE CASCADE
);


CREATE TABLE "UserRoles" (
    "UserId" INTEGER NOT NULL,
    "RoleId" INTEGER NOT NULL,
    "AssignedAt" TEXT NOT NULL DEFAULT (CURRENT_TIMESTAMP),
    CONSTRAINT "PK_UserRoles" PRIMARY KEY ("UserId", "RoleId"),
    CONSTRAINT "FK_UserRoles_Roles_RoleId" FOREIGN KEY ("RoleId") REFERENCES "Roles" ("RoleId") ON DELETE RESTRICT,
    CONSTRAINT "FK_UserRoles_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("UserId") ON DELETE CASCADE
);


CREATE UNIQUE INDEX "IX_Departments_Name" ON "Departments" ("Name");


CREATE UNIQUE INDEX "IX_Positions_Name" ON "Positions" ("Name");


CREATE UNIQUE INDEX "IX_Roles_Name" ON "Roles" ("Name");


CREATE INDEX "IX_TeamMembers_UserId" ON "TeamMembers" ("UserId");


CREATE UNIQUE INDEX "IX_Teams_Name" ON "Teams" ("Name");


CREATE INDEX "IX_UserRoles_RoleId" ON "UserRoles" ("RoleId");


CREATE INDEX "IX_Users_DepartmentId" ON "Users" ("DepartmentId");


CREATE UNIQUE INDEX "IX_Users_Email" ON "Users" ("Email");


CREATE UNIQUE INDEX "IX_Users_Login" ON "Users" ("Login");


CREATE INDEX "IX_Users_PositionId" ON "Users" ("PositionId");


CREATE INDEX "IX_Users_Status" ON "Users" ("Status");


