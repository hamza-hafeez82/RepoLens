-- Create the RepositoryAnalyses table
CREATE TABLE IF NOT EXISTS public."RepositoryAnalyses" (
    "Id" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "UserId" UUID NOT NULL,
    "RepoUrl" TEXT NOT NULL,
    "RepoName" TEXT NOT NULL,
    "RepoOwner" TEXT NOT NULL,
    "Description" TEXT,
    "PrimaryLanguage" TEXT,
    "Stars" INTEGER NOT NULL DEFAULT 0,
    "Forks" INTEGER NOT NULL DEFAULT 0,
    "ReadmeContent" TEXT,
    "AIAnalysis" TEXT NOT NULL,
    "CreatedAt" TIMESTAMPTZ NOT NULL DEFAULT now()
);

-- Enable Row Level Security (RLS)
ALTER TABLE public."RepositoryAnalyses" ENABLE ROW LEVEL SECURITY;

-- Policy to allow users to select their own records
CREATE POLICY "Allow select for owner" ON public."RepositoryAnalyses"
    FOR SELECT
    TO authenticated
    USING (auth.uid() = "UserId");

-- Policy to allow users to insert their own records
CREATE POLICY "Allow insert for owner" ON public."RepositoryAnalyses"
    FOR INSERT
    TO authenticated
    WITH CHECK (auth.uid() = "UserId");
