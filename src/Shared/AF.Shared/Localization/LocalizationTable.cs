using System;
using System.Collections.Generic;
using AF.Shared.Catalog;
using AF.Shared.Enums;

namespace AF.Shared.Localization
{
    public static class LocalizationTable
    {
        private static readonly Dictionary<string, string> _vi = new Dictionary<string, string>(StringComparer.Ordinal);
        private static readonly Dictionary<string, string> _en = new Dictionary<string, string>(StringComparer.Ordinal);

        static LocalizationTable()
        {
            RegisterUi();
            RegisterItems();
            RegisterRecipes();
            RegisterProfessions();
            RegisterQualities();
            RegisterStructures();
            RegisterSkins();
            RegisterPrompts();
            RegisterStatuses();
            RegisterErrors();
        }

        private static void Add(string key, string vi, string en)
        {
            _vi[key] = vi;
            _en[key] = en;
        }

        public static string Get(string key, GameLanguage lang)
        {
            if (string.IsNullOrEmpty(key))
            {
                return string.Empty;
            }

            var table = lang == GameLanguage.English ? _en : _vi;
            if (table.TryGetValue(key, out var value))
            {
                return value;
            }

            var fallbackTable = lang == GameLanguage.English ? _vi : _en;
            if (fallbackTable.TryGetValue(key, out var fallbackValue))
            {
                return fallbackValue;
            }

            return key;
        }

        public static string Format(string key, GameLanguage lang, params object[] args)
        {
            string pattern = Get(key, lang);
            if (args == null || args.Length == 0)
            {
                return pattern;
            }

            try
            {
                return string.Format(pattern, args);
            }
            catch (FormatException)
            {
                return pattern;
            }
        }

        public static string GetItemName(string itemId, GameLanguage lang)
        {
            if (string.IsNullOrEmpty(itemId))
            {
                return string.Empty;
            }

            string key = "item." + itemId;
            var table = lang == GameLanguage.English ? _en : _vi;
            if (table.TryGetValue(key, out var localized))
            {
                return localized;
            }

            if (GameCatalog.Items.TryGetValue(itemId, out var def))
            {
                return def.Name;
            }

            return itemId;
        }

        public static string GetRecipeName(string recipeId, GameLanguage lang)
        {
            if (string.IsNullOrEmpty(recipeId))
            {
                return string.Empty;
            }

            string key = "recipe." + recipeId;
            var table = lang == GameLanguage.English ? _en : _vi;
            if (table.TryGetValue(key, out var localized))
            {
                return localized;
            }

            if (GameCatalog.Recipes.TryGetValue(recipeId, out var def))
            {
                return def.Name;
            }

            return recipeId;
        }

        public static string GetProfessionName(ProfessionType prof, GameLanguage lang)
        {
            return Get("prof." + prof.ToString(), lang);
        }

        public static string GetQualityName(QualityTier tier, GameLanguage lang)
        {
            return Get("quality." + tier.ToString(), lang);
        }

        public static string GetStructureName(HomesteadStructureType type, GameLanguage lang)
        {
            return Get("struct." + type.ToString(), lang);
        }

        public static string GetSkinName(string skinId, GameLanguage lang)
        {
            return Get("skin." + skinId, lang);
        }

        public static string GetSkinDescription(string skinId, GameLanguage lang)
        {
            return Get("skin." + skinId + ".desc", lang);
        }

        public static string FormatMutationLabel(CropMutationFlags flags, GameLanguage lang)
        {
            if (flags == CropMutationFlags.None) return string.Empty;
            var parts = new List<string>(4);
            if ((flags & CropMutationFlags.Giant) != 0) parts.Add(Get("mut.Giant", lang));
            if ((flags & CropMutationFlags.Crystal) != 0) parts.Add(Get("mut.Crystal", lang));
            if ((flags & CropMutationFlags.Golden) != 0) parts.Add(Get("mut.Golden", lang));
            if ((flags & CropMutationFlags.Moonlit) != 0) parts.Add(Get("mut.Moonlit", lang));
            return string.Join(" + ", parts);
        }

        public static string GetWeaponArchetypeName(WeaponArchetype archetype, GameLanguage lang)
        {
            return Get("archetype." + archetype.ToString(), lang);
        }

        public static string GetErrorMessage(string code, GameLanguage lang, string fallback = "")
        {
            if (!string.IsNullOrEmpty(code))
            {
                string key = "err." + code;
                var table = lang == GameLanguage.English ? _en : _vi;
                if (table.TryGetValue(key, out var msg))
                {
                    return msg;
                }
            }

            return !string.IsNullOrEmpty(fallback) ? fallback : (code ?? string.Empty);
        }

        public static IReadOnlyCollection<string> GetAllKeys(GameLanguage lang)
        {
            return lang == GameLanguage.English ? (IReadOnlyCollection<string>)_en.Keys : _vi.Keys;
        }

        private static void RegisterUi()
        {
            // HUD
            Add("ui.hp", "Máu", "HP");
            Add("ui.stamina", "Thể lực", "Stamina");
            Add("ui.buff_none", "Chưa có hiệu ứng thức ăn", "No active food buff");
            Add("ui.buff_active", "Hiệu ứng: {0} ({1})", "Buff: {0} ({1})");
            Add("ui.boss_name", "Vệ Binh Cổ Đại", "Ancient Sentinel");
            Add("ui.boss_staggered", "CHOÁNG! (LMB PHẢN KÍCH)", "STAGGERED! (LMB RIPOSTE)");
            Add("ui.boss_telegraph", "SẮP TẤN CÔNG!", "INCOMING STRIKE!");
            Add("ui.boss_parryable", "ĐÒN VÀNG • PARRY ĐƯỢC!", "GOLD STRIKE • PARRYABLE!");
            Add("ui.boss_unparryable", "ĐÒN ĐỎ • CẤM PARRY (NÉ)!", "RED STRIKE • UNPARRYABLE (DODGE)!");
            Add("ui.boss_phase1", "Giai đoạn 1", "Phase 1");
            Add("ui.boss_phase2", "Giai đoạn 2: CUỒNG NỘ", "Phase 2: ENRAGED");
            Add("ui.interact_prefix", "[E] ", "[E] ");
            Add("ui.build_mode", "Chế độ Xây dựng [B]", "Build Mode [B]");
            Add("ui.build_mode_active", "ĐANG XÂY DỰNG CĂN CỨ", "HOMESTEAD BUILD MODE");
            Add("ui.hotkeys_hint", "[Chuột] Xoay Cam | [Cuộn] Zoom | [MMB/V] Khóa Boss/Reset Cam | [Q/1-2] Đổi vũ khí | [Alt] Đi bộ | [Ctrl] Chuột | [Tab] RPG | [F] Máu | [Shift] Chạy | [LMB] Đánh | [RMB] Parry | [Space] Né", "[Mouse] Orbit | [Scroll] Zoom | [MMB/V] Lock-on/Reset Cam | [Q/1-2] Swap | [Alt] Walk | [Ctrl] Cursor | [Tab] RPG | [F] Flask | [Shift] Sprint | [LMB] Attack | [RMB] Parry | [Space] Dodge");
            Add("ui.camera_sensitivity_label", "Độ nhạy chuột Camera", "Camera Mouse Sensitivity");
            Add("ui.gold", "Vàng", "Gold");
            Add("ui.trip_loot", "Chiến lợi phẩm", "Trip Loot");
            Add("ui.scene_homestead", "Căn Cứ", "Homestead");
            Add("ui.scene_boss", "Đấu Trường Boss", "Boss Arena");
            Add("ui.offline", "Ngoại tuyến", "Offline");
            Add("ui.online", "Trực tuyến", "Online");
            Add("ui.connected", "Đã kết nối", "Connected");
            Add("ui.disconnected", "Ngắt kết nối", "Disconnected");
            Add("ui.status_feed", "Trạng thái", "Status");

            // Tabs
            Add("ui.tab_inventory", "Túi đồ", "Inventory");
            Add("ui.tab_professions", "Nghề nghiệp", "Professions");
            Add("ui.tab_crafting", "Chế tác", "Crafting");
            Add("ui.tab_trade", "Giao dịch", "Trade");
            Add("ui.tab_escrow", "Đặt rèn", "Escrow");
            Add("ui.tab_lobby", "Co-op & Căn cứ", "Co-op & Home");
            Add("ui.tab_settings", "Cài đặt", "Settings");

            // Buttons
            Add("ui.register", "Đăng ký", "Register");
            Add("ui.login", "Đăng nhập", "Login");
            Add("ui.logout", "Đăng xuất", "Sign Out");
            Add("ui.equip", "Trang bị", "Equip");
            Add("ui.equipped", "Đang mặc", "Equipped");
            Add("ui.cook", "Nấu ăn", "Cook");
            Add("ui.forge", "Rèn ngay", "Forge");
            Add("ui.create_trade", "Tạo giao dịch", "Create Trade");
            Add("ui.update_offer", "Cập nhật đề nghị", "Update Offer");
            Add("ui.lock", "Khóa", "Lock");
            Add("ui.unlock", "Mở khóa", "Unlock");
            Add("ui.confirm", "Xác nhận", "Confirm");
            Add("ui.cancel", "Hủy", "Cancel");
            Add("ui.create_escrow", "Tạo đơn đặt rèn", "Create Escrow");
            Add("ui.accept", "Nhận đơn", "Accept");
            Add("ui.complete", "Hoàn thành", "Complete");
            Add("ui.visit", "Ghé thăm", "Visit");
            Add("ui.return_home", "Về nhà", "Return Home");
            Add("ui.place", "Đặt công trình", "Place");
            Add("ui.rotate", "Xoay [R]", "Rotate [R]");
            Add("ui.move", "Di chuyển", "Move");
            Add("ui.demolish", "Phá dỡ [X]", "Demolish [X]");
            Add("ui.exit_build", "Thoát [B]", "Exit [B]");
            Add("ui.lang_vi", "Tiếng Việt", "Tiếng Việt");
            Add("ui.lang_en", "English", "English");
            Add("ui.master_volume", "Âm lượng tổng", "Master Volume");
            Add("ui.sfx_volume", "Âm lượng hiệu ứng", "SFX Volume");
            Add("ui.dev_admin_title", "Bảng Admin / Dev Test Kit [F9]", "Admin / Dev Test Kit [F9]");
            Add("ui.dev_admin_hint", "Dùng thử nhanh 3 dòng vũ khí, đồ Masterwork hành Boss hoặc Reset Cấp 1 (hoạt động cả Offline & Online Dev).", "Instantly test all 3 weapon archetypes, Masterwork endgame gear, or SL1 reset (works Offline & Online Dev).");
            Add("ui.dev_kit_weapons", "Gói Đủ 3 Vũ Khí", "All 3 Weapon Kit");
            Add("ui.dev_kit_masterwork", "Gói Masterwork (Hành Boss)", "Masterwork Endgame Kit");
            Add("ui.dev_kit_sl1", "Reset Cấp 1 (SL1)", "Reset Level 1 (SL1)");
            Add("ui.dev_refill_vitals", "Hồi Đầy Máu & Bình [F]", "Refill HP & Flasks [F]");
            Add("ui.dev_reset_boss", "Gọi lại Boss / Đổi Ác Mộng", "Reset Boss / Toggle Nightmare");
            Add("ui.difficulty_hardcore", "Chuẩn Hardcore", "Standard Hardcore");
            Add("ui.difficulty_nightmare", "Ác Mộng", "Nightmare");
            Add("ui.refresh", "Làm mới", "Refresh");
            Add("ui.create_lobby", "Tạo phòng", "Create Lobby");
            Add("ui.join_lobby", "Vào phòng", "Join");
            Add("ui.leave_lobby", "Rời phòng", "Leave");
            Add("ui.start_host", "Mở Host NGO", "Start NGO Host");
            Add("ui.shutdown_net", "Ngắt NGO", "Shutdown NGO");
            Add("ui.save_settings", "Lưu cài đặt", "Save Settings");
            Add("ui.strike", "Giật cần! [Space]", "Strike! [Space]");
            Add("ui.close", "Đóng", "Close");

            // Labels
            Add("ui.crafter_by", "Rèn bởi: {0}", "Forged by: {0}");
            Add("ui.level_req", "Yêu cầu Cấp {0}", "Requires Lv.{0}");
            Add("ui.unlocked", "Đã mở khóa", "Unlocked");
            Add("ui.locked_level", "Cần Cấp {0}", "Needs Lv.{0}");
            Add("ui.durability", "Độ bền", "Durability");
            Add("ui.attack", "Công", "ATK");
            Add("ui.defense", "Thủ", "DEF");
            Add("ui.visitor_mode_banner", "Đang thăm căn cứ của {0} (Chỉ tưới / trộm hạt giống)", "Visiting {0}'s Homestead (Water / Steal only)");
            Add("ui.username", "Tên đăng nhập", "Username");
            Add("ui.password", "Mật khẩu", "Password");
            Add("ui.display_name", "Tên hiển thị", "Display Name");
            Add("ui.backend_url", "Địa chỉ Backend", "Backend URL");
            Add("ui.level", "Cấp {0}", "Lv.{0}");
            Add("ui.xp", "{0} XP", "{0} XP");
            Add("ui.cooking_section", "Bếp Nấu & Giả Kim", "Cooking & Alchemy");
            Add("ui.forge_section", "Lò Rèn Tự Chế", "Blacksmith Forge");
            Add("ui.ingredients", "Nguyên liệu", "Ingredients");
            Add("ui.target_player", "ID Người chơi đích", "Target Player ID");
            Add("ui.gold_amount", "Số Vàng", "Gold Amount");
            Add("ui.gold_fee", "Phí công rèn (Vàng)", "Craft Fee (Gold)");
            Add("ui.recipe", "Công thức", "Recipe");
            Add("ui.status", "Trạng thái", "Status");
            Add("ui.locked", "Đã khóa", "Locked");
            Add("ui.confirmed", "Đã xác nhận", "Confirmed");
            Add("ui.allow_visit", "Cho phép bạn bè ghé thăm", "Allow Visitor Visits");
            Add("ui.allow_steal", "Cho phép trộm vặt hạt giống", "Allow Visitor Steal");
            Add("ui.steal_quota", "Giới hạn lượt trộm", "Steal Quota");
            Add("ui.steal_cooldown", "Hồi chiêu trộm (giây)", "Steal Cooldown (s)");
            Add("ui.owner_player_id", "ID Chủ nhà", "Owner Player ID");
            Add("ui.lobby_name", "Tên phòng Co-op", "Lobby Name");
            Add("ui.max_players", "Số người tối đa", "Max Players");
            Add("ui.host_address", "Địa chỉ Host", "Host Address");
            Add("ui.port", "Cổng", "Port");
            Add("ui.fishing_title", "Câu Cá — Canh Nhịp Chuẩn", "Fishing — Timing Bar");
            Add("ui.fishing_hint", "Nhấn Space hoặc nút Giật cần khi thanh trượt vào vùng vàng/xanh!", "Press Space or Strike when the marker enters the gold/green zone!");
            Add("ui.build_cost", "Chi phí xây", "Build Cost");
            Add("ui.refund_half", "Hoàn lại 50% khi phá dỡ", "50% material refund on demolish");
            Add("ui.no_equipment", "Chưa có trang bị nào.", "No equipment yet.");
            Add("ui.no_items", "Túi đồ trống.", "Inventory is empty.");
            Add("ui.no_lobbies", "Chưa có phòng nào đang mở.", "No active lobbies.");
            Add("ui.no_escrows", "Chưa có đơn đặt rèn nào.", "No escrow contracts.");
            Add("ui.player_a", "Người chơi A", "Player A");
            Add("ui.player_b", "Người chơi B", "Player B");
            Add("ui.client", "Khách hàng", "Client");
            Add("ui.blacksmith", "Thợ rèn", "Blacksmith");
            Add("ui.not_logged_in", "Chưa đăng nhập", "Not signed in");
            Add("ui.grid_cell", "Ô ({0}, {1})", "Cell ({0}, {1})");
            Add("ui.equip_primary", "Ô Chính", "Primary");
            Add("ui.equip_secondary", "Ô Phụ", "Secondary");
            Add("ui.equipped_primary", "Chính ✓", "Primary ✓");
            Add("ui.equipped_secondary", "Phụ ✓", "Secondary ✓");
            Add("ui.weapon_active", "Đang cầm: {0}", "Active: {0}");
            Add("ui.weapon_secondary_hint", "Phụ [Q]: {0}", "Off-hand [Q]: {0}");
            Add("ui.weapon_starter_blade", "Kiếm Thô Tân Thủ", "Starter Iron Blade");
            Add("ui.weapon_none", "Chưa gắn", "Empty");
            Add("ui.flask_label", "Bình máu [F]: {0}/{1}", "Flask [F]: {0}/{1}");
            Add("ui.flask_drinking", "Đang uống bình...", "Drinking flask...");
            Add("ui.charge_ready", "TỤ LỰC ĐẦY!", "CHARGED!");
            Add("ui.charging_pct", "Tụ lực {0}%", "Charging {0}%");
            Add("archetype.LightSword", "Kiếm nhẹ", "Light Sword");
            Add("archetype.HeavyGreatsword", "Đại kiếm", "Heavy Greatsword");
            Add("archetype.RangedBowStaff", "Tầm xa", "Ranged");
            Add("combat.parry", "PARRY!", "PARRY!");
            Add("combat.deflect", "GẠT ĐÒN ({0}/{1})!", "DEFLECT ({0}/{1})!");
            Add("combat.stance_broken", "PHÁ THẾ! CHOÁNG!", "STANCE BROKEN!");
            Add("combat.riposte", "PHẢN KÍCH! {0}", "RIPOSTE! {0}");
            Add("combat.charged", "TỤ LỰC! {0}", "CHARGED! {0}");
            Add("combat.dodged", "NÉ ĐÒN!", "DODGED!");
            Add("combat.unparryable", "KHÔNG THỂ PARRY!", "UNPARRYABLE!");
            Add("combat.blocked", "ĐỠ ĐÒN!", "BLOCKED!");
            Add("combat.guard_break", "VỠ THẾ! CHOÁNG!", "GUARD BREAK!");
            Add("combat.knockdown", "TÉ NGÃ!", "KNOCKED DOWN!");
            Add("combat.heal", "+{0} HP", "+{0} HP");

            // Milestone 6: Chill Farm UI
            Add("ui.farm_hub_btn", "Nông Trại [G]", "Farm Hub [G]");
            Add("ui.farm_hub_title", "TRUNG TÂM NÔNG TRẠI & KINH TẾ", "CHILL FARM & ECONOMY HUB");
            Add("ui.day_clock", "Ngày {0} • {1} ({2})", "Day {0} • {1} ({2})");
            Add("ui.phase_morning", "Buổi Sáng", "Morning");
            Add("ui.phase_afternoon", "Buổi Chiều", "Afternoon");
            Add("ui.phase_evening", "Chiều Tà", "Evening");
            Add("ui.phase_night", "Ban Đêm", "Night");
            Add("ui.seed_bar_title", "Chọn nhanh [1-9] (Đang cầm: {0})", "Quick Select [1-9] (Holding: {0})");
            Add("ui.farm_tab_bin", "Thùng Xuất Hàng", "Shipping Bin");
            Add("ui.farm_tab_shop", "Cửa Hàng Nông Trại", "Farm Shop");
            Add("ui.farm_tab_orders", "Đơn Hàng Làng", "Village Orders");
            Add("ui.farm_tab_progress", "Cột Mốc & Tủ Skin", "Milestones & Skins");
            Add("ui.sell_now", "Bán Ngay (+{0}g)", "Sell Now (+{0}g)");
            Add("ui.ship_overnight", "Bỏ Thùng Đêm (+{0}g)", "Ship Tonight (+{0}g)");
            Add("ui.pending_shipment_header", "Chờ thanh toán khi ngủ: {0} món • Tổng +{1} Vàng", "Pending overnight payout: {0} stacks • Total +{1} Gold");
            Add("ui.buy_one", "Mua x1 ({0}g)", "Buy x1 ({0}g)");
            Add("ui.buy_five", "Mua x5 ({0}g)", "Buy x5 ({0}g)");
            Add("ui.deliver_order", "Giao Đơn (+{0}g, +{1} XP)", "Deliver (+{0}g, +{1} XP)");
            Add("ui.order_completed", "Đã giao hôm nay ✓", "Completed Today ✓");
            Add("ui.order_title_harvest", "Đơn Làng: Thu Hoạch Tươi", "Village Order: Fresh Harvest");
            Add("ui.order_title_market", "Đơn Làng: Tiếp Tế Chợ Sáng", "Village Order: Market Supply");
            Add("ui.order_title_festival", "Đơn Làng: Mâm Cỗ Lễ Hội", "Village Order: Festival Feast");
            Add("ui.milestones_title", "4 Cột Mốc Ending \"Bậc Thầy Trang Trại\"", "4 Milestones: \"Master Homesteader\" Ending");
            Add("ui.milestone_1", "1. Bàn Tay Vàng (Trồng Trọt Cấp 3 hoặc Tổng cấp Đời sống ≥ 8)", "1. Golden Hands (Farming Lv.3+ or Total Life Skills ≥ 8)");
            Add("ui.milestone_2", "2. Người Bạn Của Làng (Hoàn thành {0}/5 Đơn Hàng Làng)", "2. Friend of the Village ({0}/5 Village Orders Completed)");
            Add("ui.milestone_3", "3. Bộ Sưu Tập Mùa Vụ ({0}/7 giống cây + {1}/1 nông sản Vàng)", "3. Harvest Almanac ({0}/7 crops + {1}/1 Gold quality crop)");
            Add("ui.milestone_4", "4. Xây \"Đài Vinh Quang Trang Trại\" trên vườn (Phím B)", "4. Build \"Farm Glory Monument\" on your homestead (Key B)");
            Add("ui.milestone_done", "HOÀN THÀNH ✓", "DONE ✓");
            Add("ui.milestone_pending", "CHƯA XONG", "IN PROGRESS");
            Add("ui.view_ending", "Xem Màn Vinh Danh Ending!", "View Ending Celebration!");
            Add("ui.skins_title", "Tủ Ngoại Hình & Mũ (Wardrobe)", "Wardrobe & Hat Skins");
            Add("ui.unlock_skin", "Mở Khóa ({0}g)", "Unlock ({0}g)");
            Add("ui.equip_skin", "Mặc Skin", "Equip");
            Add("ui.skin_equipped", "Đang Mặc ✓", "Equipped ✓");
            Add("ui.skin_ending_lock", "Cần Ending Nông Trại", "Requires Farm Ending");
            Add("ui.ending_title", "VINH DANH: BẬC THẦY TRANG TRẠI!", "CONGRATULATIONS: MASTER HOMESTEADER!");
            Add("ui.ending_subtitle", "Bạn đã hoàn thành nhánh Chill Farm mà không cần đụng độ Boss!\nSkin \"Chủ Trang Trại Huyền Thoại\" đã mở khóa. Bạn có thể tiếp tục cày cuốc, trang trí và săn skin vô tận!", "You reached the Chill Farm Ending completely peacefully!\n\"Master Homesteader\" skin is now unlocked. Keep farming, decorating & collecting forever!");
            Add("ui.ending_stats", "Ngày trang trại: {0}  •  Tổng Vàng nông sản: {1}g  •  Đơn hàng: {2}  •  Nông sản Vàng: {3}", "Farm Day: {0}  •  Total Farm Gold: {1}g  •  Orders: {2}  •  Gold Crops: {3}");
            Add("ui.ending_continue", "Tiếp Tục Chơi Vô Tận", "Continue Endless Play");
            Add("ui.crop_quality_silver", "Bạc", "Silver");
            Add("ui.crop_quality_gold", "Vàng", "Gold");
            Add("ui.dev_kit_farm_rich", "Farm: +5000g & Hạt/Phân/Gỗ Đá", "Farm: +5000g & Seeds/Fert/Mats");
            Add("ui.dev_kit_farm_ripen", "Farm: Làm Chín Tất Cả Cây", "Farm: Ripen All Crops Now");
            Add("ui.dev_kit_farm_milestones", "Farm: Mở 3 Mốc + Đồ Xây Đài", "Farm: Unlock 3 Milestones + Monument Mats");
            Add("ui.no_sellable_items", "Chưa có nông sản, cá, quặng hoặc món ăn để bán.", "No crops, fish, ore, or cooked dishes to sell yet.");
            Add("ui.gold_cost_tag", "{0} Vàng", "{0} Gold");

            // Chill Farm 2.0: Mutations, Almanac, Pouch, Ranks, Soil, Tools, Weather, Chill BGM
            Add("ui.farm_tab_almanac", "Sổ Đột Biến & Túi Mù", "Almanac & Pouches");
            Add("mut.Giant", "Khổng Lồ", "Giant");
            Add("mut.Crystal", "Pha Lê", "Crystal");
            Add("mut.Golden", "Hoàng Kim", "Golden");
            Add("mut.Moonlit", "Ánh Trăng", "Moonlit");
            Add("soil.Normal", "Đất Thường", "Normal Soil");
            Add("soil.Fertile", "Đất Phù Sa (+1 SP, +12% ĐB)", "Fertile Soil (+1 Yield, +12% Mut)");
            Add("soil.CrystalGold", "Đất Tinh Thể (+2 SP, +28% ĐB)", "Crystal Gold Soil (+2 Yield, +28% Mut)");
            Add("tool.BasicSingle", "Nông Cụ Cấp 1 (1 Ô)", "Tool Lv.1 (1 Plot)");
            Add("tool.WideRow3", "Nông Cụ Cấp 2 (Quét 3 Ô)", "Tool Lv.2 (3 Plots)");
            Add("tool.MasterArea3x3", "Nông Cụ Cấp 3 (Quét 3x3)", "Tool Lv.3 (3x3 Area)");
            Add("weather.Sunny", "☀ Nắng Đẹp", "☀ Sunny");
            Add("weather.Rainy", "🌧 Mưa Tự Tưới (+Pha Lê)", "🌧 Rainy (+Crystal Mut)");
            Add("rank.1", "Hạng 1 • Tập Sự", "Rank 1 • Apprentice");
            Add("rank.2", "Hạng 2 • Thợ Vườn", "Rank 2 • Gardener");
            Add("rank.3", "Hạng 3 • Điền Chủ", "Rank 3 • Landowner");
            Add("rank.4", "Hạng 4 • Nghệ Nhân", "Rank 4 • Artisan");
            Add("rank.5", "Hạng 5 • Đại Bậc Thầy", "Rank 5 • Grandmaster");
            Add("ui.farm_rank_header", "Hạng Nông Trại hiện tại: {0}  •  Nông cụ: {1}", "Current Farm Rank: {0}  •  Tool: {1}");
            Add("ui.rank_up_title", "Thăng Hạng Tiếp Theo: {0}", "Next Promotion: {0}");
            Add("ui.rank_up_req", "Cần Trồng trọt Lv.{0} ({1}) • Thu {2}/{3} vụ • Tìm {4}/{5} đột biến • {6}/{7} đơn • {8}/{9}g", "Needs Farming Lv.{0} ({1}) • Harvest {2}/{3} • Mutations {4}/{5} • Orders {6}/{7} • {8}/{9}g");
            Add("ui.rank_up_btn", "Thăng Hạng Ngay!", "Promote Rank Now!");
            Add("ui.rank_maxed", "Đã đạt Hạng Tối Đa (Đại Bậc Thầy) ✓", "Maximum Farm Rank Reached ✓");
            Add("ui.rank_locked_seed", "Cần Hạng {0}", "Needs Rank {0}");
            Add("ui.tool_upgrades_title", "Nâng Cấp Nông Cụ Đồng Loạt", "AoE Farm Tool Upgrades");
            Add("ui.upgrade_tool_btn", "Nâng ({0}g + NL)", "Upgrade ({0}g + Mats)");
            Add("ui.tool_owned", "Đã Nâng ✓", "Unlocked ✓");
            Add("ui.almanac_title", "Sổ Sưu Tập Đột Biến (Đủ 4/4 loại của 1 cây → Thưởng 1 Túi Mù Huyền Thoại!)", "Mutation Almanac (Collect 4/4 mutations per crop → Claim Legendary Mystery Pouch!)");
            Add("ui.pouch_section_title", "Túi Mù Hạt Giống Huyền Thoại đang có: x{0}", "Legendary Mystery Seed Pouches: x{0}");
            Add("ui.open_pouch_btn", "Mở 1 Túi Mù Ngay! (Gacha)", "Open 1 Mystery Pouch!");
            Add("ui.claim_pouch_btn", "Nhận Túi Mù ✓", "Claim Pouch ✓");
            Add("ui.pouch_claimed", "Đã Nhận ✓", "Claimed ✓");
            Add("ui.mutated_crops_header", "Nông Sản Đột Biến Giá Cao (Bán Trực Tiếp)", "Prized Mutated Harvests (Direct Sell)");
            Add("ui.sell_mutated_btn", "Bán (+{0}g)", "Sell (+{0}g)");
            Add("ui.seed_page_btn", "Đổi Trang [{0}/{1}]", "Page [{0}/{1}]");
            Add("ui.chill_music_toggle", "Nhạc nền Chill Nông Trại", "Cozy Farm Background Music");
            Add("ui.dev_kit_farm_mutations", "Farm 2.0: Ép Đột Biến Full + Chín Cây", "Farm 2.0: Force Full Mutations & Ripen");
            Add("ui.dev_kit_farm_pouch", "Farm 2.0: +3 Túi Mù + Hạng 5 + Tool 3x3", "Farm 2.0: +3 Pouches + Rank 5 + 3x3 Tool");
            Add("ui.dev_toggle_weather", "Farm 2.0: Đổi Thời Tiết (Nắng ↔ Mưa)", "Farm 2.0: Toggle Weather (Sunny ↔ Rainy)");

            // Milestone 7: Cozy Fishing 2.0 UI
            Add("ui.fish_hub_btn", "Câu Cá [K]", "Fishing [K]");
            Add("ui.fish_hub_title", "TRUNG TÂM CÂU CÁ & HỒ TRƯNG BÀY", "COZY FISHING & TROPHY AQUARIUM");
            Add("ui.fish_tab_gear", "Cần & Mồi", "Rods & Bait");
            Add("ui.fish_tab_almanac", "Bách Khoa & Kỷ Lục", "Almanac & Records");
            Add("ui.fish_tab_rank", "Thăng Hạng Câu Cá", "Fishing Ranks");
            Add("ui.fish_tab_aquarium", "Hồ Trưng Bày & Bán Cá", "Aquarium & Market");
            Add("rod.Bamboo", "Cần Tre Tân Thủ", "Bamboo Rod");
            Add("rod.IronRiver", "Cần Sắt Bờ Sông", "Iron River Rod");
            Add("rod.MoonCrystal", "Cần Pha Lê Ánh Trăng", "Moon Crystal Rod");
            Add("rod.EpicCoral", "Cần San Hô Sử Thi", "Epic Coral Rod");
            Add("rod.SeaGodLegendary", "Cần Thần Biển Huyền Thoại", "Sea-God Legendary Rod");
            Add("fishrank.1", "Hạng 1 • Câu Dạo", "Rank 1 • Pond Novice");
            Add("fishrank.2", "Hạng 2 • Ngư Dân Sông", "Rank 2 • River Angler");
            Add("fishrank.3", "Hạng 3 • Thợ Săn Cá Hiếm", "Rank 3 • Rare Hunter");
            Add("fishrank.4", "Hạng 4 • Bậc Thầy Vực Sâu", "Rank 4 • Abyssal Master");
            Add("fishrank.5", "Hạng 5 • Thần Câu Biển Cả", "Rank 5 • Sea-God Angler");
            Add("rarity.Common", "Thường", "Common");
            Add("rarity.Rare", "Hiếm", "Rare");
            Add("rarity.Epic", "Sử Thi", "Epic");
            Add("rarity.Legendary", "Huyền Thoại", "Legendary");
            Add("fishmut.Giant", "Khổng Lồ", "Giant");
            Add("fishmut.Crystal", "Pha Lê", "Crystal");
            Add("fishmut.Moonlit", "Ánh Trăng", "Moonlit");
            Add("fishmut.Golden", "Hoàng Kim", "Golden");
            Add("zone.Shallow", "Nước Nông", "Shallows");
            Add("zone.Deep", "Vùng Nước Sâu", "Deep Water");
            Add("zone.Whirlpool", "Xoáy Nước Cá Hiếm", "Rare Whirlpool");
            Add("ui.fishing_phase_cast", "BƯỚC 1: QUĂNG CẦN • Giữ/Nhấn [Space] hoặc nút Quăng Cần để chọn lực & vùng nước!", "STEP 1: CAST • Press [Space] or Cast to choose power & water zone!");
            Add("ui.fishing_phase_wait", "BƯỚC 2: CHỜ CÁ CẮN... Để ý phao trên mặt hồ (đừng giật hụt)!", "STEP 2: WATCH BOBBER... Wait for the splash & bite signal!");
            Add("ui.fishing_phase_bite", "! CÁ CẮN RỒI ! BẤM [Space] / [GIẬT CẦN] NGAY!", "! BITE ! PRESS [Space] / [HOOK] NOW!");
            Add("ui.fishing_phase_reel", "BƯỚC 3: KÉO CO • Giữ [Space]/[Giữ Kéo] để đẩy thanh xanh bám theo cá!", "STEP 3: REEL IN • Hold [Space]/[Hold Reel] to keep green bar on fish!");
            Add("ui.fishing_treasure", "Rương Kho Báu đang nổi! Rê thanh xanh lên rương để ăn thưởng!", "Treasure Chest surfaced! Hover green bar over chest to claim!");
            Add("ui.fishing_cast_btn", "Quăng Cần [Space]", "Cast Rod [Space]");
            Add("ui.fishing_hook_btn", "Giật Cần [Space]", "Hook Fish [Space]");
            Add("ui.fishing_reel_btn", "Giữ Kéo Cá [Space / LMB]", "Hold to Reel [Space / LMB]");
            Add("ui.fish_craft_rod", "Chế Tạo ({0}g)", "Craft ({0}g)");
            Add("ui.fish_equip_rod", "Cầm Cần Này", "Equip Rod");
            Add("ui.fish_rod_equipped", "Đang Cầm ✓", "Equipped ✓");
            Add("ui.fish_equip_bait", "Gắn Mồi ({0})", "Attach Bait ({0})");
            Add("ui.fish_unequip_bait", "Gỡ Mồi ✓", "Remove Bait ✓");
            Add("ui.fish_almanac_claim", "Nhận Mốc #{0} (+{1}g)", "Claim Milestone #{0} (+{1}g)");
            Add("ui.fish_almanac_done", "Đã Nhận ✓", "Claimed ✓");
            Add("ui.fish_rank_header", "Hạng Câu Cá: {0}  •  Cần: {1}  •  Mồi: {2}", "Fishing Rank: {0}  •  Rod: {1}  •  Bait: {2}");
            Add("ui.fish_rank_req", "Cần Câu Cá Lv.{0} ({1}) • Đã bắt {2}/{3} • Bách khoa {4}/{5} loài • Đột biến+Kỷ lục {6}/{7} • {8}/{9}g", "Needs Fishing Lv.{0} ({1}) • Caught {2}/{3} • Species {4}/{5} • Mut+Records {6}/{7} • {8}/{9}g");
            Add("ui.aquarium_header", "Hồ Trưng Bày: {0}/6 con  •  Buff Tộc Chiến: +{1} HP, +{2}% Hồi Thể Lực  •  Thưởng chờ: +{3}g", "Aquarium: {0}/6 fish  •  Passive Buff: +{1} HP, +{2}% Stam Regen  •  Pending: +{3}g");
            Add("ui.aquarium_collect_btn", "Nhận Vàng Hồ Cá (+{0}g)", "Collect Pond Gold (+{0}g)");
            Add("ui.aquarium_put_btn", "Thả Vào Hồ", "Put in Pond");
            Add("ui.aquarium_remove_btn", "Lấy Ra", "Remove");
            Add("ui.fish_sell_btn", "Bán (+{0}g)", "Sell (+{0}g)");
            Add("ui.dev_fish_starter", "Câu Cá 2.0: +Mồi & Vật Liệu Cần", "Fishing 2.0: +Baits & Rod Materials");
            Add("ui.dev_fish_max", "Câu Cá 2.0: Hạng 5 + Cần Thần Biển + Cá ĐB", "Fishing 2.0: Rank 5 + Sea-God Rod + Mutated");
            Add("ui.dev_fish_whirlpool", "Câu Cá 2.0: Gọi Xoáy Nước Cá Hiếm Ngay", "Fishing 2.0: Spawn Rare Whirlpool Now");
            Add("ui.fishing_nibble", "...có bóng cá lượn tới! Đừng giật vội!", "...a fish shadow is nibbling! Wait for it!");
            Add("ui.fishing_recast_btn", "Quăng Tiếp Ngay [Space]", "Cast Again [Space]");
            Add("ui.fishing_stand_btn", "Đứng Dậy [Esc]", "Stand Up [Esc]");
            Add("ui.fishing_new_species", "★ LOÀI MỚI BÁCH KHOA!", "★ NEW ALMANAC SPECIES!");
            Add("ui.fishing_new_record", "★ KỶ LỤC KÍCH THƯỚC MỚI!", "★ NEW SIZE RECORD!");
            Add("ui.fishing_streak_tag", "Chuỗi Câu x{0} (+{1}% XP & Đột Biến)", "Catch Streak x{0} (+{1}% XP & Mut)");
            Add("ui.fishing_archetype_smooth", "Êm dịu", "Smooth");
            Add("ui.fishing_archetype_darter", "Nhảy vọt", "Darter");
            Add("ui.fishing_archetype_sinker", "Ghì đáy", "Sinker");
            Add("ui.fishing_archetype_frenzy", "Cuồng nộ", "Frenzy");

            // Milestone 8: Mining & Blacksmithing 2.0 UI
            Add("ui.forge_hub_btn", "Lò Rèn & Mỏ [H]", "Forge & Mine [H]");
            Add("ui.forge_hub_title", "LÒ RÈN BẬC THẦY & MỎ KHOÁNG SẢN 2.0", "MASTER BLACKSMITH FORGE & MINING 2.0");
            Add("ui.forge_tab_craft", "Rèn Phôi & Phù Chú", "Blank Forge & Runes");
            Add("ui.forge_tab_enhance", "Cường Hóa & Sửa Đồ", "Enhance & Repair");
            Add("ui.forge_tab_gems", "Khảm Ngọc & Geode", "Gem Socket & Geodes");
            Add("ui.forge_tab_mining", "Khai Khoáng & Cuốc", "Mining & Pickaxes");
            Add("ui.forge_tab_almanac", "Sổ Tay Khoáng Sản", "Mineral Almanac");
            Add("pickaxe.Wood", "Cuốc Gỗ Tân Thủ", "Wood Pickaxe");
            Add("pickaxe.Iron", "Cuốc Sắt Cứng", "Iron Pickaxe");
            Add("pickaxe.Gold", "Cuốc Vàng Tinh Luyện", "Gold Pickaxe");
            Add("pickaxe.Mythril", "Cuốc Mythril Ánh Xanh", "Mythril Pickaxe");
            Add("pickaxe.Void", "Cuốc Hư Không Huyền Thoại", "Void Legendary Pickaxe");
            Add("minerank.1", "Hạng 1 • Thợ Đào Tập Sự", "Rank 1 • Quarry Novice");
            Add("minerank.2", "Hạng 2 • Thợ Mỏ Lành Nghề", "Rank 2 • Ore Striker");
            Add("minerank.3", "Hạng 3 • Thợ Săn Quặng Quý", "Rank 3 • Crystal Seeker");
            Add("minerank.4", "Hạng 4 • Bậc Thầy Địa Chất", "Rank 4 • Master Prospector");
            Add("minerank.5", "Hạng 5 • Chúa Tể Hầm Mỏ", "Rank 5 • Deep-Earth Lord");
            Add("smithrank.1", "Hạng 1 • Thợ Rèn Tập Sự (Đồng cấp +2)", "Rank 1 • Apprentice Smith (Tier +2)");
            Add("smithrank.2", "Hạng 2 • Thợ Rèn Lò Lửa (Đồng cấp +4)", "Rank 2 • Hearth Smith (Tier +4)");
            Add("smithrank.3", "Hạng 3 • Nghệ Nhân Búa Thép (Đồng cấp +6)", "Rank 3 • Steel Artisan (Tier +6)");
            Add("smithrank.4", "Hạng 4 • Đại Sư Rèn Đúc (Đồng cấp +8)", "Rank 4 • Master Forger (Tier +8)");
            Add("smithrank.5", "Hạng 5 • Thần Rèn Huyền Thoại (Đồng cấp +10)", "Rank 5 • Mythic Forgemaster (Tier +10)");
            Add("ui.forge_minigame_title", "RÈN BÚA NHỊP ĐỘ • NHỊP {0}/{1}", "FORGE HAMMER RHYTHM • STRIKE {0}/{1}");
            Add("ui.forge_minigame_hint", "Giữ thanh nhiệt vùng Đỏ Cam và bấm [Space] / Đập Búa đúng vùng Vàng Hoàn Hảo!", "Keep heat in the Orange zone and press [Space] / Hammer inside the Gold Perfect zone!");
            Add("ui.forge_hammer_btn", "Đập Búa! [Space]", "Strike Anvil! [Space]");
            Add("ui.forge_blank_rune_label", "Gắn Phù Chú vào Phôi Rèn (Chỉ gắn được lúc rèn mới):", "Socket Blank Rune (Craft-time only):");
            Add("ui.forge_no_rune", "Không gắn Phù Chú", "No Rune");
            Add("ui.forge_use_protection", "Dùng Bùa Bảo Hiểm (Còn x{0}) — Chống mất 5% chỉ số & chống vỡ", "Use Protection Charm (x{0} left) — Prevents -5% loss & shatter");
            Add("ui.forge_buy_charm", "Mua Bùa Bảo Hiểm ({0}g)", "Buy Protection Charm ({0}g)");
            Add("ui.forge_enhance_btn", "Cường Hóa +{0} (Tỉ lệ: {1}%)", "Enhance to +{0} ({1}%)");
            Add("ui.forge_repair_btn", "Sửa Đầy Độ Bền ({0}g)", "Full Repair ({0}g)");
            Add("ui.forge_dismantle_btn", "Phân Rã (Thu hồi Ngọc & Quặng)", "Dismantle (Recover Gems & Ores)");
            Add("ui.forge_socket_gem_btn", "Khảm {0}", "Socket {0}");
            Add("ui.forge_crack_geode_btn", "Đập Búa Mở Geode", "Crack Geode with Hammer");
            Add("ui.forge_craft_pickaxe", "Rèn Cuốc ({0}g)", "Craft Pickaxe ({0}g)");
            Add("ui.forge_equip_pickaxe", "Cầm Cuốc Này", "Equip Pickaxe");
            Add("ui.forge_rank_header", "Hạng Thợ Rèn: {0}  •  Điểm lên hạng: {1}/{2}  •  Vượt cấp: {3}/3  •  Đại Thành Công: {4}", "Blacksmith Rank: {0}  •  Points: {1}/{2}  •  Over-tier: {3}/3  •  Great: {4}");
            Add("ui.mine_rank_header", "Hạng Thợ Mỏ: {0}  •  Cuốc: {1}  •  Mỏ: {2}  •  Điểm Yếu: {3}  •  Geode: {4}", "Mining Rank: {0}  •  Pickaxe: {1}  •  Mined: {2}  •  Sweet-Spots: {3}  •  Geodes: {4}");
            Add("ui.mine_rank_req", "Cần Đào {0}/{1} • Điểm Yếu {2}/{3} • Geode {4}/{5} • Khoáng sản {6}/{7} • Cuốc: {8}", "Needs Mined {0}/{1} • Sweet-Spots {2}/{3} • Geodes {4}/{5} • Minerals {6}/{7} • Pickaxe: {8}");
            Add("ui.forge_rank_req", "Cần Điểm Thành Công {0}/{1} (đồng cấp +1, vượt k cấp +2^k) • Vượt Cấp {2}/3", "Needs Success Points {0}/{1} (same +1, over k +2^k) • Over-tier {2}/3");
            Add("ui.guard_name", "Vệ Binh Hắc Thiết", "Obsidian Sentinel Guard");
            Add("ui.elite_guard_name", "Tinh Anh Thủ Đền", "Elite Shrine Warden");
            Add("ui.combat_crit", "BẠO KÍCH! -{0}", "CRIT! -{0}");
            Add("ui.combat_lifesteal", "+{0} HP (Hút máu)", "+{0} HP (Lifesteal)");
            Add("ui.mine_sweet_spot", "ĐIỂM YẾU x2!", "SWEET SPOT x2!");
            Add("ui.dev_m8_starter", "Mỏ & Rèn 2.0: +Cuốc, Geode, Ngọc, Phù Chú & Bùa", "Mine & Forge 2.0: +Pickaxe, Geodes, Gems, Runes & Charms");
            Add("ui.dev_m8_max", "Mỏ & Rèn 2.0: Full Hạng 5 + Cuốc Hư Không + Đủ Đá", "Mine & Forge 2.0: Rank 5 + Void Pickaxe + Full Gems/Mats");
            Add("ui.equip_meta_detail", "Cường hóa +{0} • Xịt: {1}/3 • Đại TC: +{2}% • Phù chú: {3} • Ngọc ({4}/2): {5}", "Enhance +{0} • Fails: {1}/3 • Great: +{2}% • Rune: {3} • Gems ({4}/2): {5}");

            // Milestone 9: Cooking & Alchemy 2.0 UI
            Add("ui.cook_hub_btn", "Bếp & Thuốc [J]", "Cook & Alch [J]");
            Add("ui.cook_hub_title", "BẾP NẤU & VẠC GIẢ KIM 2.0", "CULINARY & ALCHEMY HUB 2.0");
            Add("ui.cook_tab_cooking", "Bếp Nấu Ăn", "Cooking Pot");
            Add("ui.cook_tab_alchemy", "Vạc Giả Kim (Thuốc)", "Alchemy Cauldron");
            Add("ui.cook_tab_flask", "Bình Máu [F] & Buff", "Flask [F] & Buffs");
            Add("ui.cook_tab_rank", "Hạng Đầu Bếp & Giả Kim", "Chef & Alchemist Rank");
            Add("ui.cook_tab_almanac", "Sổ Tay Ẩm Thực & Dược", "Culinary Almanac");
            Add("ui.cook_minigame_title", "CANH NHIỆT & KHUẤY VẠC • NHỊP {0}/{1}", "HEAT & STIR RHYTHM • BEAT {0}/{1}");
            Add("ui.cook_minigame_hint", "Canh thanh trượt vào vùng Vàng Nhiệt Lý Tưởng rồi bấm [Space] / Khuấy Nhiệt!", "Stop the needle inside the Gold Ideal Heat zone with [Space] / Stir Now!");
            Add("ui.cook_minigame_btn", "Khuấy / Canh Lửa! [Space]", "Stir / Control Heat! [Space]");
            Add("ui.cook_quality_Normal", "Thường", "Normal");
            Add("ui.cook_quality_Delicious", "Ngon (+25%)", "Delicious (+25%)");
            Add("ui.cook_quality_Masterpiece", "Tuyệt Phẩm (+50%)", "Masterpiece (+50%)");
            Add("ui.cook_consume_now_toggle", "Chế xong dùng buff ngay (tắt = cất vào Túi đồ để mang đi đánh Boss / bán)", "Auto-consume on craft (off = store in Bag for Boss fights or trading)");
            Add("ui.cook_craft_minigame", "Nấu / Pha (Mini-game)", "Craft (Minigame)");
            Add("ui.cook_quick_craft", "Nấu Nhanh (Đã mở)", "Quick Craft (Unlocked)");
            Add("ui.cook_quick_locked", "Cần chế {0}/3 lần (hoặc Hạng 4)", "Needs {0}/3 crafts (or Rank 4)");
            Add("ui.cook_consume_btn", "Dùng Ngay ({0})", "Consume ({0})");
            Add("ui.cook_elixir_none", "Thuốc Giả Kim: Chưa uống", "Elixir: None");
            Add("ui.cook_elixir_active", "Thuốc: {0} [{1}] ({2})", "Elixir: {0} [{1}] ({2})");
            Add("ui.cook_elixir_combat_badge", "CHIẾN ĐẤU", "COMBAT");
            Add("ui.cook_elixir_lifeskill_badge", "ĐỜI SỐNG", "LIFE-SKILL");
            Add("ui.cook_flask_current", "Bình Máu [F] Bậc {0}/5  •  Số bình: {1}  •  Hồi: +{2} HP / +{3} Thể lực", "Healing Flask [F] Tier {0}/5  •  Charges: {1}  •  Heal: +{2} HP / +{3} Stamina");
            Add("ui.cook_flask_upgrade_btn", "Nâng Lên Bậc {0} ({1}g)", "Upgrade to Tier {0} ({1}g)");
            Add("ui.cook_flask_max", "Bình Máu [F] đã đạt Bậc Tối Thượng (5/5)!", "Healing Flask [F] is at Supreme Tier (5/5)!");
            Add("ui.cook_rank_header", "Hạng hiện tại: {0}  •  Đã chế: {1} món/thuốc  •  Tuyệt Phẩm: {2}  •  Bình Máu: Bậc {3}/5", "Current Rank: {0}  •  Crafted: {1}  •  Masterpieces: {2}  •  Flask: Tier {3}/5");
            Add("ui.cook_rank_req", "Lên Hạng {0}: Nghề Cấp {1}/{2} • Đã chế {3}/{4} • Tuyệt Phẩm {5}/{6} • Phí {7}g (Thưởng +{8}g)", "To Rank {0}: Prof Lv {1}/{2} • Crafted {3}/{4} • Masterpieces {5}/{6} • Fee {7}g (Reward +{8}g)");
            Add("ui.cook_rank_up_btn", "Thăng Hạng {0} (Nhận +{1}g)", "Rank Up to {0} (+{1}g Reward)");
            Add("ui.cook_almanac_header", "Sổ Tay Ẩm Thực & Dược Điển: {0}/{1} món  •  Nội tại +20% thời gian Buff: {2}", "Culinary & Alchemy Almanac: {0}/{1}  •  +20% Buff Duration Passive: {2}");
            Add("ui.cook_almanac_claim", "Nhận Mốc {0} ({1}/{2} món)", "Claim Milestone {0} ({1}/{2})");
            Add("cookrank.1", "Hạng 1 • Bếp Tập Sự & Thảo Dược", "Rank 1 • Hearth Apprentice");
            Add("cookrank.2", "Hạng 2 • Đầu Bếp & Điều Chế Sơ Cấp", "Rank 2 • Tavern Chef & Brewer");
            Add("cookrank.3", "Hạng 3 • Nghệ Nhân Hương Vị & Đan Dược", "Rank 3 • Culinary & Potion Artisan");
            Add("cookrank.4", "Hạng 4 • Đại Sư Ngự Thiện & Giả Kim", "Rank 4 • Royal Master & Alchemist");
            Add("cookrank.5", "Hạng 5 • Thần Trù & Luyện Đan Tối Thượng", "Rank 5 • Grand Sovereign Alchechef");
            Add("ui.dev_m9_starter", "Bếp & Giả Kim 2.0: +Nguyên Liệu & Cấp 3", "Cook & Alch 2.0: +Ingredients & Lv.3");
            Add("ui.dev_m9_max", "Bếp & Giả Kim 2.0: Hạng 5 + Bình 5 + Thuốc Full", "Cook & Alch 2.0: Rank 5 + Flask 5 + Full Elixirs");

            // Milestone 10: Local 2-Window & LAN Multiplayer UX
            Add("ui.online_players_title", "Người chơi đang Online / Gần đây", "Online & Recent Players");
            Add("ui.online_players_empty", "Chưa có người chơi khác đang trực tuyến.", "No other players online right now.");
            Add("ui.quick_trade_btn", "Giao dịch", "Trade");
            Add("ui.quick_visit_btn", "Ghé vườn", "Visit Home");
            Add("ui.host_ip_label", "IP Máy Chủ NGO", "NGO Host IP");
            Add("ui.host_ip_local_btn", "127.0.0.1 (1 máy)", "127.0.0.1 (Same PC)");
            Add("ui.host_ip_lan_btn", "Tự lấy IP LAN", "Auto LAN IP");
            Add("ui.quick_login_p1", "Vào nhanh P1 (hero1)", "Quick Login P1 (hero1)");
            Add("ui.quick_login_p2", "Vào nhanh P2 (hero2)", "Quick Login P2 (hero2)");
            Add("ui.you_tag", "(Bạn)", "(You)");
            Add("ui.online_badge", "Online", "Online");
            Add("ui.recent_badge", "Vừa hoạt động", "Recent");

            // Milestone 11: Stylized Chibi Graphics & MOBA HUD
            Add("ui.ground_indicator_label", "Chỉ báo tầm đánh trên đất", "Ground Range Indicator");
            Add("ui.skill_attack", "Đánh", "Attack");
            Add("ui.skill_parry", "Đỡ đòn", "Parry");
            Add("ui.skill_dodge", "Lướt né", "Dodge");
            Add("ui.skill_flask", "Bình máu", "Flask");
            Add("ui.skill_swap", "Đổi vũ khí", "Swap");
            Add("ui.skill_sprint", "Chạy", "Sprint");
            Add("ui.hp_lv_prefix", "Cấp", "Lv");
            Add("ui.skin_switcher_btn", "Đổi Skin [C]", "Skins [C]");
            Add("ui.skin_switcher_title", "Tủ Nhân Vật & Ngoại Hình", "Characters & Skins");
            Add("ui.skin_switcher_hint", "Chọn nhân vật hoặc bộ ngoại hình (tự đồng bộ khi chơi Co-op).", "Choose your character or skin (syncs automatically in Co-op).");
            Add("ui.skin_free_tag", "Miễn phí", "Free");
            Add("ui.modular_demo_title", "Demo 7 Khúc Giáp (Bật/Tắt từng bộ phận)", "7-Part Modular Demo (Toggle Parts)");
            Add("ui.modular_reset", "Hiện Đủ 7 Phần", "Show All 7 Parts");
            Add("ui.modular_slot_head", "Đầu", "Head");
            Add("ui.modular_slot_torso", "Thân", "Torso");
            Add("ui.modular_slot_arms", "Tay", "Arms");
            Add("ui.modular_slot_hands", "Bàn Tay", "Hands");
            Add("ui.modular_slot_pelvis", "Hông", "Pelvis");
            Add("ui.modular_slot_legs", "Chân", "Legs");
            Add("ui.modular_slot_feet", "Bàn Chân", "Feet");
            Add("ui.heavy_armor_demo_title", "Giáp Nặng Modular (Mặc / Tháo từng món)", "Heavy Armor Modular (Toggle Pieces)");
            Add("ui.heavy_armor_equip_all", "Mặc Cả Bộ", "Equip Full Set");
            Add("ui.heavy_armor_unequip_all", "Tháo Giáp", "Unequip All");
            Add("ui.shield_equipped_btn", "Khiên: Đang đeo", "Shield: Equipped");
            Add("ui.shield_unequipped_btn", "Khiên: Đã tháo", "Shield: Unequipped");
            Add("ui.armor_slot_head", "Mũ", "Helmet");
            Add("ui.armor_slot_chest", "Áo Giáp", "Chest");
            Add("ui.armor_slot_gloves", "Găng Tay", "Gloves");
            Add("ui.armor_slot_pants", "Quần Giáp", "Pants");
            Add("ui.armor_slot_boots", "Giày Giáp", "Boots");
        }

        private static void RegisterItems()
        {
            Add("item.seed_wheat", "Hạt Lúa Mì", "Wheat Seed");
            Add("item.seed_herb", "Hạt Thảo Dược", "Herb Seed");
            Add("item.seed_fiber", "Hạt Sợi Bền", "Fiber Seed");
            Add("item.seed_carrot", "Hạt Cà Rốt Bạc", "Carrot Seed");
            Add("item.seed_strawberry", "Hạt Dâu Tây Ngọt", "Strawberry Seed");
            Add("item.seed_pumpkin", "Hạt Bí Ngô Khổng Lồ", "Pumpkin Seed");
            Add("item.seed_blueberry", "Hạt Việt Quất Sương", "Frost Blueberry Seed");
            Add("item.seed_sunflower", "Hạt Hoa Hướng Dương", "Sunflower Seed");
            Add("item.seed_jade_grape", "Hạt Nho Ngọc Bích", "Jade Grape Seed");
            Add("item.seed_crystal_lotus", "Hạt Sen Pha Lê", "Crystal Lotus Seed");
            Add("item.seed_moon_orb", "[Huyền Thoại] Hạt Tinh Cầu Trăng", "[Legendary] Moon Orb Seed");
            Add("item.seed_phoenix_blossom", "[Huyền Thoại] Hạt Hoa Phượng Hoàng", "[Legendary] Phoenix Blossom Seed");
            Add("item.seed_crystal_fruit", "[Huyền Thoại] Hạt Quả Pha Lê Cổ", "[Legendary] Ancient Crystal Fruit Seed");
            Add("item.item_mystery_seed_pouch", "Túi Mù Hạt Giống Huyền Thoại", "Legendary Mystery Seed Pouch");

            AddCropLocalization("crop_wheat", "Lúa Mì Vàng", "Golden Wheat");
            AddCropLocalization("crop_herb", "Thảo Dược Trăng", "Moon Herb");
            AddCropLocalization("crop_fiber", "Sợi Bền Chắc", "Tough Fiber");
            AddCropLocalization("crop_carrot", "Cà Rốt Bạc", "Silver Carrot");
            AddCropLocalization("crop_strawberry", "Dâu Tây Ngọt", "Sweet Strawberry");
            AddCropLocalization("crop_pumpkin", "Bí Ngô Khổng Lồ", "Giant Pumpkin");
            AddCropLocalization("crop_blueberry", "Việt Quất Sương", "Frost Blueberry");
            AddCropLocalization("crop_sunflower", "Hoa Hướng Dương Hoàng Kim", "Golden Sunflower");
            AddCropLocalization("crop_jade_grape", "Nho Ngọc Bích", "Jade Grape");
            AddCropLocalization("crop_crystal_lotus", "Hoa Sen Pha Lê", "Crystal Lotus");
            AddCropLocalization("crop_moon_orb", "Tinh Cầu Mặt Trăng", "Moon Orb");
            AddCropLocalization("crop_phoenix_blossom", "Hoa Phượng Hoàng Lửa", "Phoenix Blossom");
            AddCropLocalization("crop_crystal_fruit", "Quả Pha Lê Cổ Đại", "Ancient Crystal Fruit");

            Add("item.fert_speed", "Phân Bón Tăng Tốc", "Speed-Gro Fertilizer");
            Add("item.fert_quality", "Phân Bón Phẩm Chất", "Quality Fertilizer");

            Add("item.fish_river", "Cá Hồi Sông", "River Trout");
            Add("item.fish_abyssal", "Lươn Vực Thẳm", "Abyssal Eel");
            Add("item.fish_golden_koi", "Cá Chép Vàng", "Golden Koi");
            Add("item.fish_sun_perch", "Cá Rô Nắng", "Sunburst Perch");
            Add("item.fish_mud_catfish", "Cá Trê Đêm", "Dusk Catfish");
            Add("item.fish_silver_dace", "Cá Mương Bạc", "Silver Dace");
            Add("item.fish_rain_carp", "Cá Chép Mưa", "Raindrop Carp");
            Add("item.fish_jade_snapper", "Cá Hồng Ngọc", "Jade Snapper");
            Add("item.fish_lantern_fish", "Cá Đèn Lồng Sâu", "Abyssal Lanternfish");
            Add("item.fish_storm_marlin", "Cá Kiếm Bão Tố", "Storm Marlin");
            Add("item.fish_moon_stingray", "Cá Đuối Ánh Trăng", "Moonlit Stingray");
            Add("item.fish_crystal_arowana", "[Huyền Thoại] Cá Rồng Pha Lê", "[Legendary] Crystal Arowana");
            Add("item.fish_phoenix_betta", "[Huyền Thoại] Cá Phượng Hoàng", "[Legendary] Phoenix Betta");
            Add("item.fish_leviathan_king", "[Huyền Thoại] Hải Long Vương", "[Legendary] Abyssal Leviathan");

            Add("item.bait_wheat_bran", "Mồi Cám Lúa Mì", "Wheat Bran Bait");
            Add("item.bait_herb_worm", "Mồi Giun Thảo Mộc", "Herb Glowworm Bait");
            Add("item.bait_crystal_dust", "Mồi Bột Pha Lê", "Crystal Shimmer Bait");
            Add("item.bait_seagod_aura", "Mồi Hào Quang Thần Biển", "Sea-God Aura Bait");

            Add("item.ore_iron", "Quặng Sắt", "Iron Ore");
            Add("item.ore_coal", "Than Đá", "Coal");
            Add("item.ore_gold", "Quặng Vàng", "Gold Ore");
            Add("item.ore_mythril", "Quặng Mythril", "Mythril Ore");
            Add("item.ore_ancient_crystal", "Khoáng Thạch Cổ Đại", "Ancient Crystal Ore");

            Add("item.geode_rough", "Đá Geode Thô", "Rough Geode");
            Add("item.geode_crystal", "Đá Geode Pha Lê", "Crystal Geode");

            Add("item.mat_wood", "Gỗ Thông", "Pine Wood");
            Add("item.mat_stone", "Đá Thô", "Rough Stone");
            Add("item.mat_legendary_blank", "Phôi Khoáng Thạch Huyền Thoại", "Legendary Ore Blank");
            Add("item.charm_forge_protection", "Bùa Bảo Hiểm Lò Rèn", "Forge Protection Charm");

            Add("item.gem_ruby", "Ngọc Hồng Lựu (+10 Công)", "Crimson Ruby (+10 ATK)");
            Add("item.gem_sapphire", "Ngọc Lam (+15 TL, +12% Tụ Lực)", "Azure Sapphire (+15 Stam, +12% Charge)");
            Add("item.gem_emerald", "Ngọc Lục Bảo (+30 Máu, +8 Thủ)", "Verdant Emerald (+30 HP, +8 DEF)");
            Add("item.gem_topaz", "Ngọc Hoàng Ngọc (+0.06s Parry)", "Sunlit Topaz (+0.06s Parry)");
            Add("item.gem_obsidian", "Ngọc Hắc Diện (+12% Chí Mạng)", "Shadow Obsidian (+12% Crit)");
            Add("item.gem_aquamarine", "Ngọc Hải Lam (+12% May Mắn Câu Cá)", "Tide Aquamarine (+12% Fish Luck)");
            Add("item.gem_amber", "Ngọc Hổ Phách (+10% Đột Biến, +15% Sản Lượng)", "Verdant Amber (+10% Mut, +15% Yield)");
            Add("item.gem_citrine", "Ngọc Hoàng Tinh (+18% Rớt Khoáng/Geode)", "Deep Citrine (+18% Mine Drop)");

            Add("item.rune_lifesteal", "Phù Chú Huyết Thực (8% Hút Máu)", "Bloodthirst Rune (8% Lifesteal)");
            Add("item.rune_crit_surge", "Phù Chú Đoạt Mệnh (+15% Crit, +35% ST Crit)", "Precision Surge Rune (+15% Crit, +35% Crit DMG)");
            Add("item.rune_stamina_siphon", "Phù Chú Cuồng Phong (+8 Thể Lực/Đòn)", "Wind Siphon Rune (+8 Stam/Hit)");
            Add("item.rune_charged_mastery", "Phù Chú Cự Thần (+30% ST Tụ Lực)", "Titan Charge Rune (+30% Charged DMG)");
            Add("item.rune_parry_execution", "Phù Chú Phản Sát (+35% ST Riposte, +0.04s Parry)", "Riposte Edge Rune (+35% Riposte, +0.04s Parry)");
            Add("item.rune_iron_bulwark", "Phù Chú Thiết Bích (+14 Thủ, -12% Sát Thương)", "Iron Bulwark Rune (+14 DEF, -12% DMG Taken)");

            Add("item.drop_beast_fang", "Nanh Quái Thú", "Beast Fang");
            Add("item.drop_boss_core", "Lõi Vệ Binh", "Sentinel Core");

            Add("item.food_hearty_stew", "Súp Thịnh Soạn", "Hearty Stew");
            Add("item.food_iron_tonic", "Thuốc Tăng Lực Sắt", "Iron Tonic");
            Add("item.food_golden_feast", "Đại Tiệc Hoàng Kim", "Golden Feast");
            Add("item.food_berry_jam", "Mứt Dâu Ngọt", "Sweet Berry Jam");
            Add("item.food_pumpkin_pie", "Bánh Bí Ngô Thơm", "Spiced Pumpkin Pie");
            Add("item.food_crystal_sashimi", "Sashimi Pha Lê (Hồi Thể Lực)", "Crystal Sashimi (+Stam Regen)");
            Add("item.food_abyssal_parry_soup", "Súp Vực Thẳm (+Cửa Sổ Parry)", "Abyssal Reflex Broth (+Parry Window)");
            Add("item.food_golden_ginger_koi", "Cá Chép Gừng (+ST Tụ Lực)", "Ginger Golden Koi (+Charged DMG)");
            Add("item.food_storm_marlin_steak", "Bít Tết Cá Kiếm Bão (Công & Tụ Lực)", "Storm Marlin Steak (+ATK & Charge)");
            Add("item.food_seagod_hotpot", "Lẩu Thần Biển (Buff Chiến Đấu Toàn Diện)", "Sea-God Hotpot (Full Combat Buff)");
            Add("item.food_crystal_herb_risotto", "Cơm Thảo Mộc Pha Lê (+40 Máu, +12% Công)", "Crystal Herb Risotto (+40 HP, +12% ATK)");
            Add("item.food_moonlit_koi_banquet", "Yến Tiệc Cá Chép Trăng (+70 Máu, +0.06s Parry)", "Moonlit Koi Banquet (+70 HP, +0.06s Parry)");
            Add("item.food_dragon_sovereign_feast", "Đại Yến Long Vương (+110 Máu, +30% Công)", "Dragon Sovereign Feast (+110 HP, +30% ATK)");

            Add("item.elixir_crit_fury", "Linh Dược Bạo Kích (+12% Crit, +25% ST Crit)", "Elixir of Crit Fury (+12% Crit, +25% Crit DMG)");
            Add("item.elixir_parry_focus", "Linh Dược Phản Đòn (+25% Riposte, +18 TL khi Parry)", "Elixir of Parry Focus (+25% Riposte, +18 Stam on Parry)");
            Add("item.elixir_vampiric", "Linh Dược Huyết Thực (+8% Hút Máu)", "Vampiric Blood Elixir (+8% Lifesteal)");
            Add("item.elixir_iron_skin", "Linh Dược Thiết Giáp (-14% ST Nhận, +20% Hồi TL)", "Iron Bastion Elixir (-14% DMG Taken, +20% Stam Regen)");
            Add("item.elixir_farm_mutation", "Thuốc Đột Biến Thảo Mộc (+15% Đột Biến, +25% Sản Lượng)", "Verdant Mutation Elixir (+15% Farm Mut, +25% Yield)");
            Add("item.elixir_fishing_luck", "Thuốc May Mắn Hồ Câu (+18% Cá Hiếm, Rộng Thanh Xanh)", "Tidecaller Luck Elixir (+18% Fish Luck, Wider Bar)");
            Add("item.elixir_mining_fortune", "Thuốc Thấu Thị Quặng Ngọc (+22% Rớt Quặng & Geode)", "Deepvein Fortune Elixir (+22% Mining Drops)");
            Add("item.elixir_forge_blessing", "Thuốc Khai Lò Thần Công (+8% Tỉ Lệ Cường Hóa)", "Anvil Blessing Elixir (+8% Enhance Success)");

            Add("item.equip_iron_blade", "Kiếm Sắt", "Iron Blade");
            Add("item.equip_guardian_mail", "Giáp Hộ Vệ", "Guardian Mail");
            Add("item.equip_sentinel_greatsword", "Đại Kiếm Vệ Binh", "Sentinel Greatsword");
            Add("item.equip_golden_blade", "Kiếm Vàng Ròng", "Golden Blade");
            Add("item.equip_mythril_aegis", "Khiên Giáp Mythril", "Mythril Aegis");
            Add("item.equip_hunter_bow", "Cung Thợ Săn", "Hunter's Bow");
            Add("item.equip_arcane_staff", "Trượng Cổ Ngữ", "Arcane Staff");
            Add("item.equip_legend_sunblade", "[Huyền Thoại] Thần Kiếm Thái Dương", "[Legendary] Solaris Dawnblade");
            Add("item.equip_legend_leviathan_greatsword", "[Huyền Thoại] Đại Kiếm Hải Long", "[Legendary] Leviathan Abyssbreaker");
            Add("item.equip_legend_astral_staff", "[Huyền Thoại] Tinh Tú Nguyệt Trượng", "[Legendary] Astral Moonspire Staff");
        }

        private static void RegisterRecipes()
        {
            Add("recipe.recipe_hearty_stew", "Súp Thịnh Soạn", "Hearty Stew");
            Add("recipe.recipe_iron_tonic", "Thuốc Tăng Lực Sắt", "Iron Tonic");
            Add("recipe.recipe_golden_feast", "Đại Tiệc Hoàng Kim", "Golden Feast");
            Add("recipe.recipe_berry_jam", "Mứt Dâu Ngọt", "Sweet Berry Jam");
            Add("recipe.recipe_pumpkin_pie", "Bánh Bí Ngô Thơm", "Spiced Pumpkin Pie");
            Add("recipe.recipe_crystal_sashimi", "Sashimi Pha Lê", "Crystal Sashimi");
            Add("recipe.recipe_abyssal_parry_soup", "Súp Vực Thẳm (Parry)", "Abyssal Reflex Broth");
            Add("recipe.recipe_golden_ginger_koi", "Cá Chép Vàng Hấp Gừng", "Ginger Golden Koi");
            Add("recipe.recipe_storm_marlin_steak", "Bít Tết Cá Kiếm Bão", "Storm Marlin Steak");
            Add("recipe.recipe_seagod_hotpot", "Lẩu Thần Biển", "Sea-God Hotpot");
            Add("recipe.recipe_bait_wheat_bran", "Mồi Cám Lúa Mì (x5)", "Wheat Bran Bait (x5)");
            Add("recipe.recipe_bait_herb_worm", "Mồi Giun Thảo Mộc (x5)", "Herb Glowworm Bait (x5)");
            Add("recipe.recipe_bait_crystal_dust", "Mồi Bột Pha Lê (x5)", "Crystal Shimmer Bait (x5)");
            Add("recipe.recipe_bait_seagod_aura", "Mồi Hào Quang Thần Biển (x5)", "Sea-God Aura Bait (x5)");
            Add("recipe.recipe_iron_blade", "Kiếm Sắt", "Iron Blade");
            Add("recipe.recipe_guardian_mail", "Giáp Hộ Vệ", "Guardian Mail");
            Add("recipe.recipe_sentinel_greatsword", "Đại Kiếm Vệ Binh", "Sentinel Greatsword");
            Add("recipe.recipe_golden_blade", "Kiếm Vàng Ròng", "Golden Blade");
            Add("recipe.recipe_mythril_aegis", "Khiên Giáp Mythril", "Mythril Aegis");
            Add("recipe.recipe_hunter_bow", "Cung Thợ Săn", "Hunter's Bow");
            Add("recipe.recipe_arcane_staff", "Trượng Cổ Ngữ", "Arcane Staff");
            Add("recipe.recipe_charm_protection", "Bùa Bảo Hiểm Lò Rèn", "Forge Protection Charm");
            Add("recipe.recipe_legend_sunblade", "[Huyền Thoại] Thần Kiếm Thái Dương", "[Legendary] Solaris Dawnblade");
            Add("recipe.recipe_legend_leviathan_greatsword", "[Huyền Thoại] Đại Kiếm Hải Long", "[Legendary] Leviathan Abyssbreaker");
            Add("recipe.recipe_legend_astral_staff", "[Huyền Thoại] Tinh Tú Nguyệt Trượng", "[Legendary] Astral Moonspire Staff");
            Add("recipe.recipe_crystal_herb_risotto", "Cơm Thảo Mộc Pha Lê", "Crystal Herb Risotto");
            Add("recipe.recipe_moonlit_koi_banquet", "Yến Tiệc Cá Chép Trăng", "Moonlit Koi Banquet");
            Add("recipe.recipe_dragon_sovereign_feast", "Đại Yến Long Vương", "Dragon Sovereign Feast");
            Add("recipe.recipe_elixir_crit_fury", "Linh Dược Bạo Kích", "Elixir of Crit Fury");
            Add("recipe.recipe_elixir_parry_focus", "Linh Dược Phản Đòn", "Elixir of Parry Focus");
            Add("recipe.recipe_elixir_vampiric", "Linh Dược Huyết Thực", "Vampiric Blood Elixir");
            Add("recipe.recipe_elixir_iron_skin", "Linh Dược Thiết Giáp", "Iron Bastion Elixir");
            Add("recipe.recipe_elixir_farm_mutation", "Thuốc Đột Biến Thảo Mộc", "Verdant Mutation Elixir");
            Add("recipe.recipe_elixir_fishing_luck", "Thuốc May Mắn Hồ Câu", "Tidecaller Luck Elixir");
            Add("recipe.recipe_elixir_mining_fortune", "Thuốc Thấu Thị Quặng Ngọc", "Deepvein Fortune Elixir");
            Add("recipe.recipe_elixir_forge_blessing", "Thuốc Khai Lò Thần Công", "Anvil Blessing Elixir");
        }

        private static void RegisterProfessions()
        {
            Add("prof.Farming", "Trồng trọt", "Farming");
            Add("prof.Fishing", "Câu cá", "Fishing");
            Add("prof.Mining", "Khai khoáng", "Mining");
            Add("prof.Blacksmithing", "Thợ rèn", "Blacksmithing");
            Add("prof.CookingAlchemy", "Nấu ăn & Giả kim", "Cooking & Alchemy");
            Add("prof.Warrior", "Chiến binh", "Warrior");
        }

        private static void RegisterQualities()
        {
            Add("quality.Common", "Thường", "Common");
            Add("quality.Fine", "Tinh xảo", "Fine");
            Add("quality.Superior", "Thượng hạng", "Superior");
            Add("quality.Masterwork", "Tuyệt tác", "Masterwork");
        }

        private static void RegisterStructures()
        {
            Add("struct.FarmPlot", "Ô đất trồng cây", "Farm Plot");
            Add("struct.CookingStation", "Bếp nấu", "Cooking Station");
            Add("struct.Forge", "Lò rèn", "Forge");
            Add("struct.Chest", "Rương đồ", "Chest");
            Add("struct.Lantern", "Đèn lồng", "Lantern");
            Add("struct.Fence", "Hàng rào", "Fence");
            Add("struct.Sprinkler", "Vòi tưới 3x3", "3x3 Sprinkler");
            Add("struct.StonePath", "Đường đá lát", "Stone Path");
            Add("struct.FlowerBed", "Bồn hoa cảnh", "Flower Bed");
            Add("struct.GardenArch", "Cổng vòm vườn", "Garden Arch");
            Add("struct.Fountain", "Đài phun nước", "Fountain");
            Add("struct.BedCottage", "Chòi giường ngủ", "Farm Cottage Bed");
            Add("struct.GloryMonument", "Đài Vinh Quang", "Glory Monument");
            Add("struct.AlchemyCauldron", "Vạc Giả Kim", "Alchemy Cauldron");
        }

        private static void RegisterSkins()
        {
            Add("skin.skin_classic_farmer", "Nông Dân Cổ Điển", "Classic Farmer");
            Add("skin.skin_classic_farmer.desc", "Mũ rơm & áo xanh đồng quê quen thuộc.", "Straw hat & cozy countryside tunic.");
            Add("skin.skin_spring_gardener", "Người Làm Vườn Mùa Xuân", "Spring Gardener");
            Add("skin.skin_spring_gardener.desc", "Bộ áo xanh lá & mũ hoa cỏ tươi mát.", "Emerald tunic & leafy blossom cap.");
            Add("skin.skin_royal_chef", "Bếp Trưởng Hoàng Gia", "Royal Chef");
            Add("skin.skin_royal_chef.desc", "Áo trắng bếp trưởng & mũ đầu bếp cao sang.", "Crisp chef jacket & tall culinary toque.");
            Add("skin.skin_golden_knight", "Kỵ Sĩ Ánh Kim", "Golden Knight");
            Add("skin.skin_golden_knight.desc", "Giáp vàng rực rỡ & mũ vương miện thép.", "Burnished gold tunic & crowned helm.");
            Add("skin.skin_master_homesteader", "Chủ Trang Trại Huyền Thoại", "Master Homesteader");
            Add("skin.skin_master_homesteader.desc", "Trang phục tím hoàng gia & Vương miện Bậc Thầy Nông Trại.", "Royal plum attire & Master Homesteader Crown.");
            Add("skin.skin_chibi_knight", "Hiệp Sĩ Chibi (Knight)", "Chibi Knight");
            Add("skin.skin_chibi_knight.desc", "Nhân vật Hiệp Sĩ Chibi 3D tự tạo — miễn phí đổi ngay.", "Custom 3D Chibi Knight character — free to equip anytime.");
            Add("skin.skin_main_male", "Nhân Vật Chính (Nam Base)", "Main Base (Male)");
            Add("skin.skin_main_male.desc", "Nhân vật chính 7 bộ phận tháo lắp sẵn sàng gắn giáp — miễn phí đổi thử ngay.", "7-part modular main character ready for armor swapping — free to try anytime.");
        }

        private static void AddCropLocalization(string baseCropId, string viName, string enName)
        {
            Add("item." + baseCropId, viName, enName);
            Add("item." + baseCropId + "_silver", viName + " (Bạc)", enName + " (Silver)");
            Add("item." + baseCropId + "_gold", viName + " (Vàng)", enName + " (Gold)");
        }

        private static void RegisterPrompts()
        {
            Add("prompt.plot_empty", "Trồng cây (Ô #{0})", "Plant Crop (Plot #{0})");
            Add("prompt.plot_growing", "Tưới nước ({0} - còn {1}s)", "Water ({0} - {1}s left)");
            Add("prompt.plot_watered", "Đang lớn ({0} - còn {1}s)", "Growing ({0} - {1}s left)");
            Add("prompt.plot_ready", "Thu hoạch {0}", "Harvest {0}");
            Add("prompt.plot_visitor_water", "Tưới giúp bạn ({0})", "Help Water ({0})");
            Add("prompt.plot_visitor_steal", "Trộm vặt hạt giống ({0})", "Steal Seed ({0})");
            Add("prompt.cooking", "Mở Bếp Nấu [J]", "Open Cooking Pot [J]");
            Add("prompt.alchemy_cauldron", "Mở Vạc Giả Kim [J]", "Open Alchemy Cauldron [J]");
            Add("prompt.mining_hits", "Đập quặng ({0}/{1} nhịp)", "Mine Ore ({0}/{1} hits)");
            Add("prompt.mining_depleted", "Mỏ đang hồi phục ({0}s)", "Ore depleted ({0}s)");
            Add("prompt.mining_pickaxe_locked", "Cần {0} để đào {1}", "Requires {0} to mine {1}");
            Add("prompt.forge", "Mở Lò Rèn 2.0 [H]", "Open Forge 2.0 [H]");
            Add("prompt.terminal", "Mở Bảng Quản Lý RPG", "Open RPG Terminal");
            Add("prompt.loot_bag", "Nhặt túi chiến lợi phẩm", "Recover Loot Bag");
            Add("prompt.portal_boss", "Vào Đấu Trường Boss", "Enter Boss Arena");
            Add("prompt.portal_homestead", "Trở về Căn Cứ", "Return to Homestead");
            Add("prompt.boss_altar", "Trụ Khiêu Chiến: Triệu hồi / Đổi Độ Khó ({0})", "Challenge Altar: Reset / Switch Mode ({0})");
            Add("prompt.plot_plant_seed", "Gieo {0} (Ô #{1})", "Plant {0} (Plot #{1})");
            Add("prompt.plot_fertilize", "Bón {0} ({1} - còn {2}s)", "Fertilize with {0} ({1} - {2}s left)");
            Add("prompt.shipping_bin", "Mở Thùng Xuất Hàng", "Open Shipping Bin");
            Add("prompt.farm_shop", "Mở Cửa Hàng Nông Trại", "Open Farm Shop");
            Add("prompt.order_board", "Xem Bảng Đơn Hàng Làng", "Open Village Order Board");
            Add("prompt.farm_bed", "Đi Ngủ — Sang Sáng Hôm Sau", "Sleep — Advance to Next Morning");
            Add("prompt.glory_monument", "Đài Vinh Quang Trang Trại", "Farm Glory Monument");
            Add("prompt.chop_tree", "Chặt Gỗ Thông ({0}/3)", "Chop Pine Tree ({0}/3)");
            Add("prompt.break_rock", "Đập Đá Thô ({0}/3)", "Break Boulder ({0}/3)");
            Add("prompt.resource_depleted", "Đang mọc lại ({0}s)", "Respawning ({0}s)");
            Add("prompt.upgrade_soil", "[U] Nâng Đất → {0} (Hạng {1} • {2}g • {3})", "[U] Upgrade Soil → {0} (Rank {1} • {2}g • {3})");
        }

        private static void RegisterStatuses()
        {
            Add("status.DODGED", "Né đòn thành công!", "DODGED! Evaded cleanly!");
            Add("status.PARRIED", "Đỡ đòn hoàn hảo! Boss bị choáng!", "Perfect parry! Boss staggered!");
            Add("status.GUARD_BROKEN", "Cạn thể lực khi đỡ — BỊ CHOÁNG!", "Stamina depleted while guarding — GUARD BROKEN!");
            Add("status.KNOCKED_DOWN", "Bị đánh văng ngã! Có thể ấn Space để lướt dậy khi bắt đầu ngồi dậy.", "Knocked down! Press Space to dodge-cancel once getting up.");
            Add("status.HIT", "Trúng đòn! (-{0} HP)", "Hit! (-{0} HP)");
            Add("status.DEFEATED_SOFTCORE", "Bạn đã gục ngã! Chiến lợi phẩm rơi tại chỗ, trang bị giảm độ bền.", "Defeated! Trip loot dropped in bag, gear durability reduced.");
            Add("status.BOSS_DEFEATED", "Đã hạ gục Vệ Binh Cổ Đại!", "Ancient Sentinel defeated!");
            Add("status.BOSS_PHASE2", "Vệ Binh Cổ Đại bước vào CUỒNG NỘ (Phase 2)!", "Ancient Sentinel enters ENRAGED Phase 2!");
            Add("status.BOSS_RESET_DIFFICULTY", "Đã triệu hồi lại Vệ Binh Cổ Đại — {0} ({1} HP)!", "Summoned Ancient Sentinel — {0} ({1} HP)!");
            Add("status.WEAPON_SWAPPED", "Đã chuyển vũ khí: {0}", "Switched weapon: {0}");
            Add("status.FLASK_USED", "Đã uống Bình Máu (+{0} HP, còn {1} bình).", "Drank Healing Flask (+{0} HP, {1} left).");
            Add("status.FLASK_EMPTY", "Đã hết Bình Máu! Về Căn Cứ để hồi đầy.", "Out of Healing Flasks! Return to Homestead to refill.");
            Add("status.FLASK_INTERRUPTED", "Bị đánh ngắt nhịp uống Bình Máu!", "Flask drinking interrupted by hit!");
            Add("status.DEV_KIT_WEAPONS", "[Admin] Đã cấp đủ 3 dòng vũ khí + Giáp (bấm Q để đổi vũ khí).", "[Admin] Granted all 3 weapon archetypes + Armor (press Q to swap).");
            Add("status.DEV_KIT_MASTERWORK", "[Admin] Đã cấp full đồ Tuyệt tác (Masterwork) + Đại Tiệc Hoàng Kim + 50,000 Vàng!", "[Admin] Granted full Masterwork endgame gear + Golden Feast buff + 50,000 Gold!");
            Add("status.DEV_KIT_SL1", "[Admin] Đã gỡ toàn bộ trang bị & buff — sẵn sàng test Cấp 1 (SL1)!", "[Admin] Unequipped all gear & cleared buff — ready for Level 1 (SL1) test!");
            Add("status.DEV_VITALS_REFILLED", "[Admin] Đã hồi đầy Máu, Thể lực và 3/3 Bình Máu [F].", "[Admin] Restored full HP, Stamina, and 3/3 Healing Flasks [F].");
            Add("status.PLANTED", "Đã gieo hạt trên ô đất #{0}.", "Planted seed on plot #{0}.");
            Add("status.WATERED", "Đã tưới nước ô đất #{0}.", "Watered plot #{0}.");
            Add("status.HARVESTED", "Đã thu hoạch ô đất #{0}!", "Harvested plot #{0}!");
            Add("status.HELP_WATERED", "Đã tưới giúp ô đất #{0} của bạn bè!", "Helped water friend's plot #{0}!");
            Add("status.STOLEN", "Đã trộm vặt 1 hạt giống từ ô đất #{0}!", "Snatched 1 seed from plot #{0}!");
            Add("status.PLACED", "Đã đặt {0} tại ({1}, {2}).", "Placed {0} at ({1}, {2}).");
            Add("status.MOVED", "Đã di chuyển {0} tới ({1}, {2}).", "Moved {0} to ({1}, {2}).");
            Add("status.DEMOLISHED", "Đã phá dỡ {0} và thu hồi 50% vật liệu.", "Demolished {0} and refunded 50% materials.");
            Add("status.VISITOR_READONLY", "Bạn đang thăm căn cứ người khác — chỉ được tưới nước hoặc trộm hạt giống.", "Visiting another homestead — only watering or stealing seeds is allowed.");
            Add("status.FISHING_PERFECT", "Canh nhịp TUYỆT HẢO! Bắt được {0} (+{1} XP Câu cá)!", "PERFECT timing! Caught {0} (+{1} Fishing XP)!");
            Add("status.FISHING_GOOD", "Bắt được {0} (+{1} XP Câu cá).", "Caught {0} (+{1} Fishing XP).");
            Add("status.FISHING_RARE", "CÁ HIẾM! Bắt được {0} (+{1} XP Câu cá)!", "RARE CATCH! Caught {0} (+{1} Fishing XP)!");
            Add("status.MINING_HIT", "Đập trúng mỏ! Nhận {0} x{1} ({2} nhịp còn lại).", "Struck ore! Gained {0} x{1} ({2} hits left).");
            Add("status.MINING_DEPLETED", "Mỏ đã vỡ vụn! Sẽ hồi phục sau {0}s.", "Ore vein depleted! Respawns in {0}s.");
            Add("status.MINING_RARE", "Khai khoáng xuất sắc! Nhận thêm quặng hiếm {0}!", "Lucky strike! Bonus rare {0}!");
            Add("status.FORGED", "Rèn thành công {0} [{1}]!", "Forged {0} [{1}]!");
            Add("status.COOKED", "Nấu xong {0}! Đã kích hoạt hiệu ứng.", "Cooked {0}! Food buff activated.");
            Add("status.LOGGED_IN", "Đăng nhập thành công: {0}.", "Signed in as {0}.");
            Add("status.REGISTERED", "Đăng ký thành công: {0}.", "Registered as {0}.");
            Add("status.SIGNED_OUT", "Đã đăng xuất.", "Signed out.");
            Add("status.NETWORK_HOSTING", "Đang mở phòng Co-op (Host) trên cổng {0}.", "Hosting Co-op session on port {0}.");
            Add("status.NETWORK_CONNECTED", "Đã tham gia phòng Co-op tại {0}:{1}.", "Connected to Co-op host at {0}:{1}.");
            Add("status.NETWORK_STOPPED", "Đã ngắt kết nối Co-op.", "Co-op network stopped.");
            Add("status.VISITING_HOMESTEAD", "Đang ghé thăm căn cứ của {0}.", "Visiting {0}'s homestead.");
            Add("status.RETURNED_HOME", "Đã trở về căn cứ của bạn.", "Returned to your homestead.");
            Add("status.FERTILIZED", "Đã bón {0} cho ô đất #{1}!", "Applied {0} to plot #{1}!");
            Add("status.HARVESTED_QUALITY", "Thu hoạch {0} x{1} [{2}] (+{3} XP Trồng trọt)!", "Harvested {0} x{1} [{2}] (+{3} Farming XP)!");
            Add("status.SOLD_NOW", "Đã bán {0} x{1}, nhận +{2} Vàng!", "Sold {0} x{1} for +{2} Gold!");
            Add("status.QUEUED_SHIPMENT", "Đã bỏ {0} x{1} vào Thùng Xuất Hàng (+{2} Vàng khi ngủ).", "Placed {0} x{1} in Shipping Bin (+{2} Gold on sleep).");
            Add("status.BOUGHT_ITEM", "Đã mua {0} x{1} (-{2} Vàng).", "Purchased {0} x{1} (-{2} Gold).");
            Add("status.ORDER_DELIVERED", "Hoàn thành Đơn Hàng Làng! Nhận +{0} Vàng và +{1} XP!", "Village Order Delivered! +{0} Gold & +{1} XP!");
            Add("status.SLEPT_NEW_DAY", "Ngày {0}! Thu +{1} Vàng xuất hàng, {2} cây chín, {3} ô tưới tự động.", "Day {0}! Earned +{1}g shipped, {2} crops ripened, {3} auto-watered.");
            Add("status.SKIN_UNLOCKED", "Đã mở khóa ngoại hình: {0}!", "Unlocked skin: {0}!");
            Add("status.SKIN_EQUIPPED", "Đã mặc ngoại hình: {0}!", "Equipped skin: {0}!");
            Add("status.FARM_ENDING_UNLOCKED", "CHÚC MỪNG! Đạt Ending \"Bậc Thầy Trang Trại\" & mở khóa Skin Huyền Thoại!", "CONGRATULATIONS! Reached \"Master Homesteader\" Ending & unlocked Legendary Skin!");
            Add("status.SPRINKLER_WATERED", "Vòi tưới 3x3 đã tưới tự động {0} ô đất!", "3x3 Sprinkler auto-watered {0} plot(s)!");
            Add("status.GATHERED_RESOURCE", "Thu được {0} x{1}!", "Gathered {0} x{1}!");
            Add("status.DEV_KIT_FARM_RICH", "[Admin] Đã cấp +5,000 Vàng, đủ 7 loại hạt giống, phân bón & gỗ/đá!", "[Admin] Granted +5,000 Gold, all 7 seeds, fertilizers & wood/stone!");
            Add("status.DEV_KIT_FARM_RIPEN", "[Admin] Toàn bộ cây đang trồng đã chín tới — sẵn sàng thu hoạch!", "[Admin] All planted crops are now ripe and ready to harvest!");
            Add("status.DEV_KIT_FARM_MILESTONES", "[Admin] Đã mở 3 Cột Mốc + cấp đủ nguyên liệu & Vàng để xây Đài Vinh Quang!", "[Admin] Unlocked 3 Milestones + granted Glory Monument materials & Gold!");
            Add("status.SOIL_UPGRADED", "Đã nâng cấp Ô #{0} lên {1}!", "Upgraded Plot #{0} to {1}!");
            Add("status.TOOL_UPGRADED", "Đã nâng cấp Nông Cụ lên {0}!", "Upgraded Farm Tool to {0}!");
            Add("status.RANK_UP_SUCCESS", "CHÚC MỪNG THĂNG HẠNG: {0}!", "PROMOTED TO {0}!");
            Add("status.POUCH_CLAIMED", "Đã nhận +1 Túi Mù Hạt Giống Huyền Thoại từ Sổ Đột Biến!", "Claimed +1 Legendary Mystery Seed Pouch from Almanac!");
            Add("status.POUCH_OPENED", "CHÚC MỪNG! Mở Túi Mù nhận được {0}!", "JACKPOT! Opened Mystery Pouch & got {0}!");
            Add("status.MUTATED_SOLD", "Đã bán nông sản đột biến {0} nhận +{1} Vàng!", "Sold mutated {0} for +{1} Gold!");
            Add("status.WEATHER_CHANGED", "Thời tiết trang trại chuyển sang: {0}", "Homestead weather is now: {0}");
            Add("status.DEV_KIT_FARM_MUTATIONS", "[Admin] Đã ép full 4 lớp Đột Biến & làm chín toàn bộ cây đang trồng!", "[Admin] Applied all 4 stacked mutations & ripened all planted crops!");
            Add("status.DEV_KIT_FARM_POUCH", "[Admin] Đã cấp +3 Túi Mù Huyền Thoại, Hạng 5 & Nông Cụ 3x3!", "[Admin] Granted +3 Mystery Pouches, Rank 5 & 3x3 Master Tool!");

            // Milestone 7: Fishing 2.0 Statuses
            Add("status.FISHING_V2_CAUGHT", "Câu được {0} ({1}cm • {2}kg) (+{3} XP)!", "Caught {0} ({1}cm • {2}kg) (+{3} XP)!");
            Add("status.FISHING_V2_RECORD", "KỶ LỤC MỚI! {0} ({1}cm • {2}kg) +{3}g thưởng!", "NEW RECORD! {0} ({1}cm • {2}kg) +{3}g bonus!");
            Add("status.FISHING_V2_TREASURE", "Kéo trúng RƯƠNG KHO BÁU: +{0}g & {1}!", "TREASURE CHEST: +{0}g & {1}!");
            Add("status.FISHING_ESCAPED", "Cá giật đứt dây mất rồi! Thử lại hoặc nâng cần câu nhé.", "The fish got away! Try again or upgrade your rod.");
            Add("status.FISHING_MISSED_BITE", "Giật hụt nhịp! Chờ phao chìm rồi bấm [Space] ngay.", "Missed the bite! Press [Space] right when bobber plunges.");
            Add("status.FISHING_ROD_CRAFTED", "Đã chế tạo & cầm {0}!", "Crafted & equipped {0}!");
            Add("status.FISHING_ROD_EQUIPPED", "Đã cầm {0}.", "Equipped {0}.");
            Add("status.FISHING_BAIT_EQUIPPED", "Đã gắn mồi: {0}.", "Attached bait: {0}.");
            Add("status.FISHING_BAIT_REMOVED", "Đã gỡ mồi câu.", "Removed fishing bait.");
            Add("status.FISHING_RANK_UP", "THĂNG HẠNG CÂU CÁ: {0}!", "FISHING PROMOTION: {0}!");
            Add("status.FISH_ALMANAC_CLAIMED", "Đã nhận thưởng Mốc Bách Khoa Cá (+{0}g)!", "Claimed Fish Almanac Milestone (+{0}g)!");
            Add("status.AQUARIUM_UPDATED", "Đã cập nhật Hồ Cá Trưng Bày!", "Updated Trophy Aquarium!");
            Add("status.AQUARIUM_COLLECTED", "Thu hoạch +{0} Vàng từ Hồ Cá Trưng Bày!", "Collected +{0} Gold from Trophy Aquarium!");
            Add("status.FISH_SOLD", "Đã bán cá {0} nhận +{1} Vàng!", "Sold {0} for +{1} Gold!");
            Add("status.WHIRLPOOL_SPAWNED", "✨ Xoáy Nước Cá Hiếm vừa xuất hiện trên mặt hồ!", "✨ A Rare Fish Whirlpool appeared on the pond!");
            Add("status.DEV_KIT_FISH_STARTER", "[Admin] Đã cấp 4 loại Mồi, Gỗ/Quặng & cá nền để chế Cần Câu!", "[Admin] Granted all 4 Baits, Wood/Ores & fish for Rod crafting!");
            Add("status.DEV_KIT_FISH_MAX", "[Admin] Đã mở Hạng 5, Cần Thần Biển & 2 Cá Huyền Thoại Đột Biến!", "[Admin] Unlocked Rank 5, Sea-God Rod & 2 Mutated Legendaries!");

            // Milestone 8: Mining & Blacksmithing 2.0 Statuses
            Add("status.MINING_SWEET_SPOT", "CHUẨN ĐIỂM YẾU! Mỏ vỡ cực mạnh → {0} x{1}!", "SWEET SPOT HIT! Crushed vein → {0} x{1}!");
            Add("status.PICKAXE_CRAFTED", "Đã rèn & cầm {0}!", "Forged & equipped {0}!");
            Add("status.PICKAXE_EQUIPPED", "Đã cầm {0}.", "Equipped {0}.");
            Add("status.MINING_RANK_UP", "THĂNG HẠNG THỢ MỎ: {0}!", "MINING PROMOTION: {0}!");
            Add("status.BLACKSMITH_RANK_UP", "THĂNG HẠNG THỢ RÈN: {0}!", "BLACKSMITH PROMOTION: {0}!");
            Add("status.GEODE_CRACKED", "Đập Geode mở ra {0}!", "Cracked Geode → {0}!");
            Add("status.MINERAL_ALMANAC_CLAIMED", "Đã nhận thưởng Mốc Khoáng Sản (+{0}g & {1} x{2})!", "Claimed Mineral Milestone (+{0}g & {1} x{2})!");
            Add("status.FORGED_GREAT", "ĐẠI THÀNH CÔNG! Rèn {0} [{1}] (+{2}% Chỉ số)!", "GREAT SUCCESS! Forged {0} [{1}] (+{2}% Stats)!");
            Add("status.ENHANCE_SUCCESS", "Cường hóa {0} lên +{1} thành công! (+{2} điểm Hạng)", "Enhanced {0} to +{1}! (+{2} Rank pts)");
            Add("status.ENHANCE_GREAT", "ĐẠI THÀNH CÔNG! {0} đạt +{1} và nhận thêm +{2}% toàn bộ chỉ số!", "GREAT SUCCESS! {0} reached +{1} (+{2}% all stats)!");
            Add("status.ENHANCE_FAIL_PROTECTED", "Đập xịt! Bùa Bảo Hiểm đã đỡ hoàn toàn thiệt hại cho {0}.", "Enhance failed! Protection Charm shielded {0} completely.");
            Add("status.ENHANCE_FAIL_DAMAGED", "Đập xịt! {0} bị giảm 5% chỉ số ({1}/3 lần xịt — xịt 3 lần sẽ vỡ đồ!).", "Enhance failed! {0} lost 5% stats ({1}/3 fails — shatters at 3!).");
            Add("status.ENHANCE_SHATTERED", "VỠ NÁT! {0} đã nát sau 3 lần xịt — trả lại {1} Ngọc đã khảm!", "SHATTERED! {0} broke after 3 unprotected fails — returned {1} socketed gem(s)!");
            Add("status.GEM_SOCKETED", "Đã khảm {0} vào {1}!", "Socketed {0} into {1}!");
            Add("status.EQUIPMENT_REPAIRED", "Đã sửa đầy độ bền cho {0}!", "Fully repaired {0}!");
            Add("status.EQUIPMENT_DISMANTLED", "Đã phân rã {0}: thu hồi {1} Ngọc, quặng & +{2}g!", "Dismantled {0}: recovered {1} gem(s), ores & +{2}g!");
            Add("status.CHARM_BOUGHT", "Đã mua {0} x{1}!", "Purchased {0} x{1}!");
            Add("status.MONSTER_DROP_RUNE", "Nhặt chiến lợi phẩm quái: {0}!", "Monster dropped {0}!");
            Add("status.MONSTER_DROP_WEAPON", "QUÁI RỚT VŨ KHÍ CÓ PHÙ CHÚ! {0} [{1}]!", "MONSTER DROPPED RUNE WEAPON! {0} [{1}]!");
            Add("status.DEV_KIT_M8_STARTER", "[Admin] Đã cấp Cuốc Vàng, Geode, 8 loại Ngọc, 6 Phù Chú, Bùa Bảo Hiểm & Quặng!", "[Admin] Granted Gold Pickaxe, Geodes, all 8 Gems, 6 Runes, Charms & Ores!");
            Add("status.DEV_KIT_M8_MAX", "[Admin] Đã mở Thợ Mỏ & Thợ Rèn Hạng 5, Cuốc Hư Không & Khoáng Thạch Huyền Thoại!", "[Admin] Unlocked Mining & Blacksmith Rank 5, Void Pickaxe & Legendary Blanks!");

            // Milestone 9: Cooking & Alchemy 2.0 Statuses
            Add("status.COOK_V2_ACTIVATED", "Chế xong {0} [{1}] — Đã kích hoạt Buff ngay!", "Crafted {0} [{1}] — Buff activated!");
            Add("status.COOK_V2_STORED", "Chế xong {0} x{1} [{2}] — Đã cất vào Túi đồ!", "Crafted {0} x{1} [{2}] — Stored in Inventory!");
            Add("status.CONSUMABLE_USED", "Đã dùng {0} [{1}] — Hiệu ứng đã kích hoạt!", "Consumed {0} [{1}] — Buff active!");
            Add("status.FLASK_UPGRADED", "Nâng cấp Bình Máu [F] lên Bậc {0} ({1} bình, +{2} HP, +{3} TL)!", "Upgraded Healing Flask [F] to Tier {0} ({1} charges, +{2} HP, +{3} Stamina)!");
            Add("status.COOK_RANK_UP", "THĂNG HẠNG BẾP & GIẢ KIM: {0} (+{1}g)!", "CHEF & ALCHEMIST PROMOTION: {0} (+{1}g)!");
            Add("status.CULINARY_ALMANAC_CLAIMED", "Đã nhận Mốc Sổ Tay Ẩm Thực & Dược #{0} (+{1}g)!", "Claimed Culinary Almanac Milestone #{0} (+{1}g)!");
            Add("status.DEV_KIT_M9_STARTER", "[Admin] Đã cấp nguyên liệu nấu ăn, thảo mộc, đá quý & Cấp 3 Bếp/Giả Kim!", "[Admin] Granted culinary/alchemy mats, gems & Cooking/Alchemy Lv.3!");
            Add("status.DEV_KIT_M9_MAX", "[Admin] Đã mở Hạng 5 Bếp & Giả Kim, Bình Máu Bậc 5/5, Sổ Tay & Thuốc Cao Cấp!", "[Admin] Unlocked Cook/Alchemy Rank 5, Flask Tier 5/5, Almanac & Elixirs!");

            // Milestone 10: Multiplayer UX Statuses
            Add("status.QUICK_LOGIN_OK", "Đã vào nhanh tài khoản {0}!", "Quick-signed in as {0}!");
            Add("status.COOP_BOSS_SCALED", "Đấu trường Co-op ({0} người): Máu Boss tăng lên {1} HP!", "Co-op Arena ({0} players): Boss HP scaled to {1}!");
            Add("status.HOST_CLOSED_COOP", "Chủ phòng đã đóng phòng Co-op — đã chuyển về chế độ Solo.", "Co-op host closed the session — returned to Solo mode.");
        }

        private static void RegisterErrors()
        {
            Add("err.INVALID_REGISTRATION", "Tên đăng nhập (3-64 ký tự) và mật khẩu không hợp lệ.", "Invalid registration details (username 3-64 chars and password required).");
            Add("err.USERNAME_TAKEN", "Tên đăng nhập đã tồn tại.", "Username already exists.");
            Add("err.INVALID_LOGIN", "Sai tên đăng nhập hoặc mật khẩu.", "Invalid username or password.");
            Add("err.PLAYER_NOT_FOUND", "Không tìm thấy người chơi.", "Player not found.");
            Add("err.INVALID_GATHER", "Vật phẩm thu thập không hợp lệ.", "Valid itemId is required.");
            Add("err.INVALID_QUANTITY", "Số lượng phải nằm trong khoảng 1 đến 10000.", "Quantity must be between 1 and 10000.");
            Add("err.INVALID_PROFESSION", "Nghề nghiệp không hợp lệ.", "Invalid profession.");
            Add("err.INVENTORY_OVERFLOW", "Túi đồ vượt quá giới hạn tối đa cho vật phẩm này.", "Inventory stack quantity would exceed maximum limit.");
            Add("err.INVALID_RECIPE", "Công thức không hợp lệ.", "Valid recipeId is required.");
            Add("err.INVALID_ITEM", "Không tìm thấy vật phẩm đầu ra của công thức.", "Recipe output item not found.");
            Add("err.INSUFFICIENT_MATERIALS", "Không đủ nguyên liệu cần thiết.", "Insufficient materials.");
            Add("err.RECIPE_LEVEL_LOCKED", "Cấp độ thành thục nghề chưa đủ để chế tác công thức này.", "Profession mastery level is too low for this recipe.");
            Add("err.INVALID_FISH_TIMING", "Độ chính xác thanh canh nhịp câu cá không hợp lệ (phải từ 0 đến 1).", "Fishing timing accuracy must be a finite number between 0 and 1.");
            Add("err.EQUIPMENT_NOT_FOUND", "Không tìm thấy trang bị.", "Equipment instance not found.");
            Add("err.NOT_EQUIPMENT_OWNER", "Bạn không sở hữu trang bị này.", "You do not own this equipment.");
            Add("err.NOT_EQUIPPABLE", "Vật phẩm này không thể trang bị.", "Item cannot be equipped.");
            Add("err.INVALID_EQUIP_SLOT", "Ô trang bị không phù hợp với loại vật phẩm này.", "Invalid equipment slot for this item.");
            Add("err.DEV_ONLY_FORBIDDEN", "Tính năng Admin/Dev Test chỉ khả dụng trong môi trường Development.", "Admin/Dev test kit is only available in Development environment.");

            // Escrow
            Add("err.INVALID_ESCROW_RECIPE", "Công thức Thợ rèn hoặc phí vàng không hợp lệ.", "Valid Blacksmithing recipeId and non-negative goldFee are required.");
            Add("err.INSUFFICIENT_GOLD", "Không đủ vàng.", "Insufficient gold.");
            Add("err.ESCROW_NOT_FOUND", "Không tìm thấy đơn đặt rèn.", "Escrow contract not found.");
            Add("err.SELF_ACCEPT_FORBIDDEN", "Không thể tự nhận đơn đặt rèn của chính mình.", "Client cannot accept their own crafting escrow contract.");
            Add("err.ESCROW_NOT_OPEN", "Đơn đặt rèn này không còn ở trạng thái mở.", "Escrow contract is no longer open.");
            Add("err.NOT_ASSIGNED_BLACKSMITH", "Chỉ thợ rèn đã nhận đơn mới có thể hoàn thành.", "Only the assigned blacksmith can complete this escrow contract.");
            Add("err.ESCROW_NOT_IN_PROGRESS", "Đơn đặt rèn không ở trạng thái đang thực hiện.", "Escrow contract is not in progress.");
            Add("err.GOLD_OVERFLOW", "Số dư vàng vượt quá giới hạn tối đa.", "Gold balance would exceed maximum limit.");
            Add("err.NOT_ESCROW_PARTICIPANT", "Chỉ người tham gia đơn đặt rèn mới có thể hủy.", "Only escrow participants may cancel this contract.");
            Add("err.ESCROW_ALREADY_FINALIZED", "Đơn đặt rèn đã hoàn thành hoặc đã hủy không thể hủy lại.", "Completed or already cancelled escrow cannot be cancelled.");

            // Homestead & Grid
            Add("err.HOMESTEAD_NOT_FOUND", "Không tìm thấy căn cứ.", "Homestead not found.");
            Add("err.INVALID_SETTINGS", "Cài đặt căn cứ không hợp lệ.", "Steal quota and cooldown must be non-negative.");
            Add("err.INVALID_PLANT_REQUEST", "Yêu cầu trồng cây không hợp lệ.", "Valid plotIndex and seedItemId are required.");
            Add("err.INVALID_SEED", "Loại hạt giống không tồn tại.", "Unknown seed item.");
            Add("err.PLOT_NOT_FOUND", "Không tìm thấy ô đất.", "Plot not found.");
            Add("err.PLOT_OCCUPIED", "Ô đất này đang có cây trồng.", "Plot already has a crop.");
            Add("err.INSUFFICIENT_SEEDS", "Không đủ hạt giống trong túi đồ.", "Insufficient seeds in inventory.");
            Add("err.INVALID_PLOT", "Chỉ số ô đất không hợp lệ.", "Invalid plot index.");
            Add("err.PLOT_EMPTY", "Ô đất đang trống.", "Plot is empty.");
            Add("err.CROP_NOT_READY", "Cây trồng chưa chín để thu hoạch.", "Crop is not ready to harvest yet.");
            Add("err.UNKNOWN_CROP", "Thiếu dữ liệu định nghĩa cây trồng.", "Crop definition missing.");
            Add("err.SELF_STEAL_FORBIDDEN", "Không thể tự trộm hạt giống ở căn cứ của mình.", "You cannot steal from your own homestead.");
            Add("err.STEAL_DISABLED", "Chủ nhà đã tắt quyền trộm vặt hạt giống.", "Owner has disabled visitor stealing.");
            Add("err.PLOT_ALREADY_STOLEN", "Ô đất này đã bị trộm trong chu kỳ sinh trưởng hiện tại.", "This plot has already been stolen from during this growth cycle.");
            Add("err.STEAL_QUOTA_EXCEEDED", "Bạn đã hết lượt trộm vặt trong thời gian hồi chiêu.", "Visitor steal quota exceeded for the current cooldown window.");
            Add("err.GRID_OUT_OF_BOUNDS", "Tọa độ nằm ngoài lưới căn cứ 20x20.", "Grid coordinates are outside the 20x20 homestead bounds.");
            Add("err.INVALID_STRUCTURE", "Loại công trình không hợp lệ.", "Invalid homestead structure type.");
            Add("err.CELL_OCCUPIED", "Ô lưới này đã có công trình khác.", "Target grid cell is already occupied.");
            Add("err.STRUCTURE_NOT_FOUND", "Không tìm thấy công trình.", "Structure not found.");
            Add("err.NOT_HOMESTEAD_OWNER", "Bạn không phải chủ sở hữu căn cứ này.", "You are not the owner of this homestead.");
            Add("err.PLOT_HAS_CROP", "Không thể phá dỡ ô đất đang có cây trồng.", "Cannot demolish a farm plot that currently has a crop.");
            Add("err.PLOT_LIMIT_REACHED", "Đã đạt giới hạn tối đa số ô đất trồng cây.", "Maximum number of farm plots reached.");
            Add("err.VISIT_DISABLED", "Chủ nhà hiện đang khóa cửa, không cho phép khách ghé thăm.", "Owner has disabled visitor access to this homestead.");
            Add("err.VISITOR_BUILD_FORBIDDEN", "Khách ghé thăm không thể xây dựng, di chuyển hoặc phá dỡ công trình.", "Visitors cannot build, move, or demolish structures.");

            // Lobby
            Add("err.INVALID_LOBBY", "Thông tin phòng Co-op không hợp lệ.", "Invalid lobby parameters.");
            Add("err.LOBBY_NOT_FOUND", "Không tìm thấy phòng Co-op.", "Lobby not found.");
            Add("err.LOBBY_CLOSED", "Phòng Co-op đã đóng.", "Lobby is closed.");
            Add("err.LOBBY_FULL", "Phòng Co-op đã đầy.", "Lobby has reached maximum capacity.");

            // Trade
            Add("err.INVALID_TARGET", "Cần chọn người chơi mục tiêu để giao dịch.", "TargetPlayerId is required.");
            Add("err.SELF_TRADE_FORBIDDEN", "Không thể tự giao dịch với chính mình.", "Cannot trade with yourself.");
            Add("err.TRADE_NOT_FOUND", "Không tìm thấy phiên giao dịch.", "Trade session not found.");
            Add("err.NOT_TRADE_PARTICIPANT", "Bạn không phải người tham gia giao dịch này.", "You are not a participant in this trade.");
            Add("err.INVALID_OFFER", "Đề nghị giao dịch không hợp lệ.", "GoldAmount must be non-negative.");
            Add("err.INVALID_OFFER_ITEMS", "Vật phẩm giao dịch không hợp lệ.", "All offered items must exist in catalog and have positive quantity.");
            Add("err.DUPLICATE_OFFER_ITEMS", "Không được đưa trùng vật phẩm trong một đề nghị.", "Duplicate ItemId in trade offer.");
            Add("err.DUPLICATE_OFFER_EQUIPMENT", "Không được đưa trùng trang bị trong một đề nghị.", "Duplicate EquipmentInstanceId in trade offer.");
            Add("err.TRADE_NOT_PENDING", "Phiên giao dịch không còn ở trạng thái chờ.", "Trade is no longer pending.");
            Add("err.INSUFFICIENT_ITEMS", "Không đủ vật phẩm trong túi đồ để giao dịch.", "Insufficient items for trade offer.");
            Add("err.INVALID_REQUEST", "Dữ liệu yêu cầu không hợp lệ.", "Request body is required.");
            Add("err.TRADE_NOT_LOCKED", "Cả hai người chơi phải khóa đề nghị trước khi xác nhận.", "Both players must lock their offers before confirming.");
            Add("err.TRADE_ASSET_VALIDATION_FAILED", "Tài sản giao dịch không còn hợp lệ; trạng thái khóa đã được đặt lại.", "Trade asset validation failed; locks have been reset.");
            Add("err.TRADE_ALREADY_FINALIZED", "Giao dịch đã hoàn tất hoặc đã hủy không thể hủy lại.", "Completed or cancelled trade cannot be cancelled.");

            // Milestone 6: Chill Farm Errors
            Add("err.INVALID_FERTILIZER", "Loại phân bón không hợp lệ.", "Invalid fertilizer item.");
            Add("err.PLOT_ALREADY_FERTILIZED", "Ô đất này đã được bón phân trong vụ này.", "This plot is already fertilized for the current crop.");
            Add("err.ITEM_NOT_BUYABLE", "Vật phẩm này không bán trong cửa hàng.", "This item is not sold in the Farm Shop.");
            Add("err.ITEM_NOT_SELLABLE", "Vật phẩm này không thể bán lấy vàng.", "This item cannot be sold.");
            Add("err.ORDER_NOT_FOUND", "Không tìm thấy đơn hàng làng cho ngày hôm nay.", "Village order not found for today.");
            Add("err.ORDER_ALREADY_COMPLETED", "Đơn hàng này đã được giao trong ngày hôm nay.", "This village order was already completed today.");
            Add("err.SKIN_NOT_FOUND", "Không tìm thấy bộ ngoại hình này.", "Cosmetic skin not found.");
            Add("err.SKIN_ALREADY_UNLOCKED", "Bạn đã mở khóa ngoại hình này rồi.", "You have already unlocked this skin.");
            Add("err.SKIN_LOCKED", "Bạn chưa mở khóa ngoại hình này.", "You have not unlocked this skin yet.");
            Add("err.SKIN_REQUIRES_ENDING", "Cần hoàn thành Ending \"Bậc Thầy Trang Trại\" để mở khóa ngoại hình này.", "Complete the \"Master Homesteader\" Ending to unlock this skin.");
            Add("err.FARM_RANK_REQUIRED", "Hạng Nông Trại chưa đủ để mở khóa mục này.", "Your Farm Rank is not high enough for this yet.");
            Add("err.SOIL_RANK_DETAIL", "Chưa đủ Hạng Nông Trại! Cần Hạng {0} (hiện tại Hạng {1}) để nâng {2}.", "Farm Rank too low! Requires Rank {0} (currently Rank {1}) to upgrade to {2}.");
            Add("err.SOIL_MATS_DETAIL", "Thiếu nguyên liệu nâng đất! Cần {0} ({1}/{2}) và {3} ({4}/{5}).", "Not enough materials for soil upgrade! Need {0} ({1}/{2}) and {3} ({4}/{5}).");
            Add("err.SOIL_MAX_TIER", "Ô đất này đã đạt cấp tối đa.", "This plot soil is already at maximum tier.");
            Add("err.TOOL_MAX_TIER", "Nông cụ đã đạt cấp tối đa.", "Farm tool is already at maximum tier.");
            Add("err.ALMANAC_INCOMPLETE", "Cần sưu tập đủ 4 dạng đột biến của loài cây này trước.", "Discover all 4 mutations for this crop first.");
            Add("err.POUCH_ALREADY_CLAIMED", "Bạn đã nhận phần thưởng Túi Mù cho loài cây này rồi.", "Almanac Mystery Pouch reward already claimed for this crop.");
            Add("err.NO_MYSTERY_POUCH", "Bạn không có Túi Mù Hạt Giống Huyền Thoại nào.", "You have no Legendary Mystery Seed Pouch.");
            Add("err.MUTATED_CROP_NOT_FOUND", "Không tìm thấy nông sản đột biến cần bán.", "Mutated crop instance not found.");
            Add("err.RANK_CONDITIONS_NOT_MET", "Chưa hoàn thành đủ điều kiện thử thách để Thăng Hạng.", "Rank-up challenge requirements are not met yet.");

            // Milestone 7: Fishing 2.0 Errors
            Add("err.FISHING_RANK_REQUIRED", "Hạng Câu Cá chưa đủ để chế tạo cần này.", "Your Fishing Rank is too low for this rod.");
            Add("err.ROD_ALREADY_OWNED", "Bạn đã sở hữu cần câu này rồi.", "You already own this fishing rod.");
            Add("err.ROD_NOT_OWNED", "Bạn chưa sở hữu cần câu này.", "You do not own this fishing rod.");
            Add("err.INVALID_BAIT", "Loại mồi câu không hợp lệ.", "Invalid fishing bait.");
            Add("err.AQUARIUM_FULL", "Hồ Trưng Bày đã đầy (tối đa 6 con cá).", "Trophy Aquarium is full (max 6 fish).");
            Add("err.NO_AQUARIUM_REWARD", "Chưa có Vàng tích lũy từ Hồ Trưng Bày (hãy thả cá & ngủ qua ngày).", "No Aquarium gold ready yet (display fish & sleep a day).");
            Add("err.ALMANAC_MILESTONE_LOCKED", "Chưa đủ số loài cá để nhận mốc Bách Khoa này.", "Discover more fish species to unlock this Almanac milestone.");
            Add("err.ALMANAC_MILESTONE_CLAIMED", "Bạn đã nhận mốc Bách Khoa Cá này rồi.", "Almanac milestone already claimed.");
            Add("err.FISH_NOT_FOUND", "Không tìm thấy con cá này trong kho trưng bày.", "Caught fish instance not found.");
            Add("err.INVALID_FISHING_ACTION", "Thông số quăng/kéo cần không hợp lệ.", "Invalid fishing cast or reel values.");

            // Milestone 8: Mining & Blacksmithing 2.0 Errors
            Add("err.PICKAXE_TIER_REQUIRED", "Cuốc hiện tại chưa đủ cứng để đào loại khoáng sản này.", "Your current pickaxe tier is too weak for this ore.");
            Add("err.MINING_RANK_REQUIRED", "Hạng Thợ Mỏ chưa đủ để chế tạo cuốc này.", "Your Mining Rank is too low for this pickaxe.");
            Add("err.PICKAXE_ALREADY_OWNED", "Bạn đã sở hữu chiếc cuốc này rồi.", "You already own this pickaxe.");
            Add("err.PICKAXE_NOT_OWNED", "Bạn chưa mở khóa chiếc cuốc này.", "You do not own this pickaxe.");
            Add("err.INVALID_GEODE", "Loại Geode không hợp lệ.", "Invalid geode item.");
            Add("err.MINERAL_MILESTONE_LOCKED", "Chưa tìm đủ khoáng sản để nhận mốc Sổ Tay này.", "Discover more minerals to unlock this milestone.");
            Add("err.MINERAL_MILESTONE_CLAIMED", "Bạn đã nhận mốc Sổ Tay Khoáng Sản này rồi.", "Mineral Almanac milestone already claimed.");
            Add("err.INVALID_RUNE", "Phù chú không hợp lệ hoặc chỉ được gắn từ phôi khi rèn mới.", "Invalid rune, or runes can only be imbued during blank forging.");
            Add("err.MAX_ENHANCE_REACHED", "Trang bị đã đạt cường hóa tối đa (+10).", "Equipment has reached maximum enhancement (+10).");
            Add("err.GEM_SLOTS_FULL", "Trang bị đã kín tối đa 2 lỗ ngọc (hãy phân rã để thu hồi ngọc).", "Equipment gem slots are full (max 2; dismantle to recover gems).");
            Add("err.INVALID_GEM", "Loại ngọc khảm không hợp lệ.", "Invalid gem item.");
            Add("err.ALREADY_FULL_DURABILITY", "Trang bị đã đầy độ bền rồi.", "Equipment is already at full durability.");

            // Milestone 9: Cooking & Alchemy 2.0 Errors
            Add("err.COOK_RANK_REQUIRED", "Hạng Đầu Bếp & Giả Kim chưa đủ cho mục này.", "Your Chef & Alchemist Rank is too low for this.");
            Add("err.QUICK_CRAFT_LOCKED", "Cần tự chế công thức này ít nhất 3 lần (hoặc đạt Hạng 4) để mở Nấu Nhanh.", "Craft this recipe 3 times via minigame (or reach Rank 4) to unlock Quick Craft.");
            Add("err.ITEM_NOT_CONSUMABLE", "Vật phẩm này không phải món ăn hay thuốc giả kim để uống.", "This item is not a consumable dish or elixir.");
            Add("err.FLASK_MAX_TIER", "Bình Máu [F] đã đạt bậc tối đa (5/5).", "Healing Flask [F] is already at maximum tier (5/5).");
            Add("err.CULINARY_RANK_CONDITIONS_NOT_MET", "Chưa đủ cấp nghề, số món đã chế hoặc số Tuyệt Phẩm để Thăng Hạng.", "Required profession level, total crafts, or Masterpieces not met yet.");
            Add("err.CULINARY_MILESTONE_LOCKED", "Chưa khám phá đủ món trong Sổ Tay để nhận mốc này.", "Discover more dishes/elixirs in the Almanac to claim this milestone.");
            Add("err.CULINARY_MILESTONE_CLAIMED", "Bạn đã nhận mốc Sổ Tay Ẩm Thực & Dược này rồi.", "Culinary Almanac milestone already claimed.");
        }
    }
}
