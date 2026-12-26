-- JARVIS 7 | Roblox Studio plugin. No HTTP, no script execution.
local Selection=game:GetService("Selection")
local Scripts=game:GetService("ScriptEditorService")
local History=game:GetService("ChangeHistoryService")
local Log=game:GetService("LogService")
local Run=game:GetService("RunService")
local toolbar=plugin:CreateToolbar("JARVIS 7")
local toggle=toolbar:CreateButton("J7","Revisar seleção local","", "JARVIS 7")
local info=DockWidgetPluginGuiInfo.new(Enum.InitialDockState.Right,false,false,410,540,330,260)
local w=plugin:CreateDockWidgetPluginGuiAsync("Jarvis7Local",info)
w.Title="JARVIS 7 · revisão local"
toggle.Click:Connect(function() w.Enabled=not w.Enabled end)
local function ui(class,parent,y,h,text)
 local x=Instance.new(class)
 x.Position=UDim2.fromOffset(0,y)
 x.Size=UDim2.new(1,0,0,h)
 x.BorderSizePixel=0
 x.BackgroundColor3=Color3.fromRGB(22,34,61)
 x.TextColor3=Color3.fromRGB(219,238,255)
 x.Font=Enum.Font.GothamMedium
 x.TextSize=13
 x.Text=text
 x.TextWrapped=true
 x.Parent=parent
 return x
end
local header=ui("TextLabel",w,0,46,"Selecione um script no Explorer. Nada é enviado pela rede.")
local edit=ui("TextBox",w,123,0,"")
edit.Size=UDim2.new(1,0,1,-205)
edit.MultiLine=true
edit.ClearTextOnFocus=false
edit.TextXAlignment=Enum.TextXAlignment.Left
edit.TextYAlignment=Enum.TextYAlignment.Top
edit.Font=Enum.Font.Code
edit.BackgroundColor3=Color3.fromRGB(10,17,34)
local function button(y,x,n,label,fn)
 local b=ui("TextButton",w,y,34,label)
 b.Position=UDim2.new(x/n,1,0,y)
 b.Size=UDim2.new(1/n,-2,0,34)
 b.BackgroundColor3=Color3.fromRGB(49,76,145)
 b.Activated:Connect(function()
  local ok,err=pcall(fn)
  if not ok then header.Text=tostring(err) end
 end)
 return b
end
local target,initial,approved
local function selected()
 local list=Selection:Get()
 assert(#list==1,"Selecione um único objeto.")
 return list[1]
end
local function reset()
 target=nil
 initial=nil
 approved=nil
end
edit:GetPropertyChangedSignal("Text"):Connect(function() approved=nil end)
Selection.SelectionChanged:Connect(reset)
local function show(text)
 assert(#text<=60000,"Texto grande demais para este painel.")
 edit.Text=text
 assert(edit.Text==text,"Texto truncado. Operação cancelada.")
 header.Text="Selecione o texto e use Ctrl+A, Ctrl+C. Revise dados privados."
end
button(48,0,2,"Script selecionado",function()
 reset()
 local s=selected()
 assert(s:IsA("LuaSourceContainer"),"Escolha Script, LocalScript ou ModuleScript.")
 local src=Scripts:GetEditorSource(s)
 show(src)
 initial=src
 target=s
end)
button(48,1,2,"Árvore local",function()
 reset()
 local root=selected()
 local rows={}
 local function visit(o,depth)
  if #rows>=250 or depth>6 then return end
  table.insert(rows,string.rep("  ",depth)..o.Name.." ["..o.ClassName.."]")
  for _,child in ipairs(o:GetChildren()) do
   if #rows>=250 then break end
   visit(child,depth+1)
  end
 end
 visit(root,0)
 show(table.concat(rows,"\n"))
end)
button(86,0,2,"Propriedades",function()
 reset()
 local o=selected()
 local lines={o:GetFullName(),o.ClassName}
 if o:IsA("BasePart") then
  table.insert(lines,"Posição "..tostring(o.Position).." · Tamanho "..tostring(o.Size).." · Anchored "..tostring(o.Anchored))
 elseif o:IsA("GuiObject") then
  table.insert(lines,"Position "..tostring(o.Position).." · Size "..tostring(o.Size).." · Visible "..tostring(o.Visible))
 end
 show(table.concat(lines,"\n"))
end)
button(86,1,2,"Erros do Output",function()
 reset()
 local rows={}
 for _,r in ipairs(Log:GetLogHistory()) do
  if r.messageType==Enum.MessageType.MessageError then
   table.insert(rows,r.message)
   if #rows>30 then table.remove(rows,1) end
  end
 end
 show(table.concat(rows,"\n"))
end)
local review=button(0,0,2,"1. Revisar",function()
 assert(target and target==selected() and initial~=edit.Text,"Carregue o script e cole a proposta.")
 assert(Scripts:GetEditorSource(target)==initial,"O script mudou. Recarregue.")
 assert(#edit.Text>0 and #edit.Text<=60000,"Tamanho inválido.")
 approved=edit.Text
 header.Text=target:GetFullName().." · substituir "..#initial.." por "..#approved.." bytes? Confira o texto antes de aplicar."
end)
local apply=button(0,1,2,"2. Aplicar",function()
 assert(not Run:IsRunning(),"Pare o teste antes de alterar.")
 assert(target and target==selected() and approved and approved==edit.Text,"Revise primeiro.")
 local obj,old,new=target,initial,approved
 reset()
 local rec=History:TryBeginRecording("JARVIS7Edit","JARVIS 7 · alterar script")
 assert(rec,"Outra operação está em andamento.")
 local ok,err=pcall(function()
  Scripts:UpdateSourceAsync(obj,function(value)
   assert(value==old,"O script mudou. Recarregue.")
   return new
  end)
 end)
 History:FinishRecording(rec,ok and Enum.FinishRecordingOperation.Commit or Enum.FinishRecordingOperation.Cancel)
 assert(ok,tostring(err))
 header.Text="Alterado sem iniciar o jogo. Ctrl+Z desfaz."
end)
review.Position=UDim2.new(0,1,1,-75)
apply.Position=UDim2.new(0.5,1,1,-75)
local clear=button(0,0,1,"Limpar",function() reset() edit.Text="" header.Text="Seleção descartada." end)
clear.Position=UDim2.new(0,1,1,-37)
