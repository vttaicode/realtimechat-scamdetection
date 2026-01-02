import { Routes, Route, Navigate } from "react-router-dom";
import "./App.css";
import Login from "./pages/Login";
import Register from "./pages/Register";
import Chat from "./pages/Chat";
import Admin from "./pages/Admin";
import { isAdminSession } from "./api";

function getToken() {
  return localStorage.getItem("token");
}

export default function App() {
  const token = getToken();
  const isAdmin = isAdminSession();
  return (
    <Routes>
      <Route path="/login" element={<Login />} />
      <Route path="/register" element={<Register />} />

      <Route path="/chat" element={token ? <Chat /> : <Navigate to="/login" />} />
      <Route
        path="/admin"
        element={
          token ? (isAdmin ? <Admin /> : <Navigate to="/chat" />) : <Navigate to="/login" />
        }
      />

      <Route
        path="*"
        element={<Navigate to={token ? (isAdmin ? "/admin" : "/chat") : "/login"} />}
      />
    </Routes>
  );
}
