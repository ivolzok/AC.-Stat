import { Navigate, Outlet, Route, Routes } from "react-router";
import { useAuth } from "./auth/AuthContext.jsx";
import AccessGate from "./components/AccessGate.jsx";
import { isTeacherAccount } from "./utils/profile.js";
import SiteLayout from "./layouts/SiteLayout.jsx";
import HomePage from "./pages/HomePage.jsx";
import LoginPage from "./pages/LoginPage.jsx";
import RegisterPage from "./pages/RegisterPage.jsx";
import VerifyEmailPage from "./pages/VerifyEmailPage.jsx";
import UserPage from "./pages/UserPage.jsx";
import ProfilePage from "./pages/ProfilePage.jsx";
import EditProfilePage from "./pages/EditProfilePage.jsx";
import PlatformsPage from "./pages/PlatformsPage.jsx";
import GroupsPage from "./pages/GroupsPage.jsx";
import GroupManagePage from "./pages/GroupManagePage.jsx";
import GroupOverviewPage from "./pages/GroupOverviewPage.jsx";
import GroupScoreboardPage from "./pages/GroupScoreboardPage.jsx";
import ContestEditorPage from "./pages/ContestEditorPage.jsx";
import ContestTaskPage from "./pages/ContestTaskPage.jsx";
import ContestDetailPage from "./pages/ContestDetailPage.jsx";
import JoinGroupPage from "./pages/JoinGroupPage.jsx";
import NotFoundPage from "./pages/NotFoundPage.jsx";
import ProblemsPage from "./pages/ProblemsPage.jsx";
import ProblemDetailPage from "./pages/ProblemDetailPage.jsx";
import AddProblemPage from "./pages/AddProblemPage.jsx";
import PoolsPage from "./pages/PoolsPage.jsx";
import PoolDetailPage from "./pages/PoolDetailPage.jsx";
import PoolEditorPage from "./pages/PoolEditorPage.jsx";

function ProtectedRoute({ teacher = false }) {
  const { user, loading } = useAuth();
  if (loading) return <main style={{ padding: "50px", textAlign: "center" }}>Проверяем авторизацию...</main>;
  if (!user) return <AccessGate />;
  if (teacher && !isTeacherAccount(user)) return <AccessGate teacher />;
  return <Outlet />;
}

export default function App() {
  return (
    <Routes>
      <Route element={<SiteLayout />}>
        <Route path="/" element={<HomePage />} />
        <Route path="/login" element={<LoginPage />} />
        <Route path="/register" element={<RegisterPage />} />
        <Route path="/confirm-email" element={<VerifyEmailPage />} />
        <Route element={<ProtectedRoute />}>
          <Route path="/account-types" element={<Navigate to="/profile/edit" replace />} />
          <Route path="/users/:id" element={<UserPage />} />
          <Route path="/profile" element={<ProfilePage />} />
          <Route path="/profile/edit" element={<EditProfilePage />} />
          <Route path="/profile/platforms" element={<PlatformsPage />} />
        </Route>
        <Route element={<ProtectedRoute />}>
          <Route path="/groups" element={<GroupsPage />} />
          <Route path="/groups/join" element={<JoinGroupPage />} />
          <Route path="/groups/:groupId" element={<GroupOverviewPage />} />
          <Route path="/groups/:groupId/scoreboard" element={<GroupScoreboardPage />} />
          <Route path="/groups/:groupId/contests/:contestId" element={<ContestDetailPage />} />
          <Route path="/groups/:groupId/contests/:contestId/tasks/:taskId" element={<ContestTaskPage />} />
          <Route path="/groups/:groupId/manage" element={<GroupManagePage />} />
          <Route path="/groups/:groupId/contests/new" element={<ContestEditorPage />} />
          <Route path="/groups/:groupId/contests/:contestId/edit" element={<ContestEditorPage />} />
        </Route>
        <Route element={<ProtectedRoute teacher />}>
          <Route path="/archive" element={<ProblemsPage scope="system" />} />
          <Route path="/archive/:problemId" element={<ProblemDetailPage scope="system" />} />
          <Route path="/archive/add" element={<AddProblemPage />} />
          <Route path="/my-problems" element={<ProblemsPage scope="my" />} />
          <Route path="/my-problems/:problemId" element={<ProblemDetailPage scope="my" />} />
          <Route path="/pools" element={<PoolsPage />} />
          <Route path="/pools/new" element={<PoolEditorPage />} />
          <Route path="/pools/:poolId" element={<PoolDetailPage />} />
          <Route path="/pools/:poolId/edit" element={<PoolEditorPage />} />
        </Route>
        <Route element={<ProtectedRoute />}><Route path="*" element={<NotFoundPage />} /></Route>
      </Route>
    </Routes>
  );
}
