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

-- Create the Profiles table linked to Supabase auth users
CREATE TABLE IF NOT EXISTS public."profiles" (
    "Id" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "UserId" UUID NOT NULL REFERENCES auth.users (id) ON DELETE CASCADE,
    "display_name" TEXT NOT NULL,
    "avatar_url" TEXT,
    "created_at" TIMESTAMPTZ DEFAULT now(),
    "updated_at" TIMESTAMPTZ DEFAULT now()
);

-- Enable Row Level Security for profiles
ALTER TABLE public."profiles" ENABLE ROW LEVEL SECURITY;

-- Policy: users can select their own profile
CREATE POLICY "Allow select for owner" ON public."profiles"
    FOR SELECT
    TO authenticated
    USING (auth.uid() = "UserId");

-- Policy: users can insert their own profile
CREATE POLICY "Allow insert for owner" ON public."profiles"
    FOR INSERT
    TO authenticated
    WITH CHECK (auth.uid() = "UserId");

-- Policy: users can update their own profile
CREATE POLICY "Allow update for owner" ON public."profiles"
    FOR UPDATE
    TO authenticated
    USING (auth.uid() = "UserId")
    WITH CHECK (auth.uid() = "UserId");

-- Policy: users can delete their own profile
CREATE POLICY "Allow delete for owner" ON public."profiles"
    FOR DELETE
    TO authenticated
    USING (auth.uid() = "UserId");

